"""Build a portable internal webcam kit from a successful P1 Actions archive."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import runpy
import subprocess
from zipfile import ZipFile, ZIP_DEFLATED

TOOLS = Path(__file__).resolve().parent
VERIFY = runpy.run_path(str(TOOLS / "verify-p1-il2cpp-archive.py"))
WORKFLOW = "U1 P1 Windows IL2CPP build and native smoke (manual)"
EXCLUDE = {"VirtualCharacterRender_BackUpThisFolder_ButDontShipItWithYourGame",
           "Virtual Character Renderer_BurstDebugInformation_DoNotShip"}


def package(root, output, run_id, sha):
    run = json.loads(subprocess.check_output([
        "gh", "run", "view", str(run_id), "-R", "playCosmos/VirtualCharacterRender",
        "--json", "attempt,headSha,conclusion,workflowName"]))
    if (run["headSha"], run["conclusion"], run["workflowName"]) != (sha, "success", WORKFLOW):
        raise ValueError("Run, source or conclusion mismatch")
    archive, = root.rglob("windows.zip")
    folder = archive.parent
    verified = VERIFY["verify"](folder, sha)
    with subprocess.Popen(["gh", "run", "view", str(run_id), "-R",
                           "playCosmos/VirtualCharacterRender", "--log", "--attempt",
                           str(run["attempt"])], stdout=subprocess.PIPE) as proc:
        hashes = [m[1].decode() for line in proc.stdout
                  if (m := re.search(rb"Z P1 Windows IL2CPP artifact SHA-256: ([0-9a-f]{64})", line))]
        if proc.wait() or hashes != [verified["archiveSha256"]]:
            raise ValueError("Archive digest not confirmed by CI build log")
    manifest = json.loads((folder / "windows.payload-sha256.json").read_bytes())
    files = [f for f in manifest["files"] if f["path"].split("/")[0] not in EXCLUDE]
    manifest["files"] = files
    data = json.dumps(manifest, indent=2).encode()
    digest = hashlib.sha256(data).hexdigest()
    receipt = dict(schema="vcr-p1-windows-artifact-download-v1", runId=run_id,
                   attempt=run["attempt"], workflowName=WORKFLOW, conclusion="success",
                   sourceSha=sha, artifactName=f"u1-p1-windows-il2cpp-{run_id}-{run['attempt']}",
                   archiveSha256=verified["archiveSha256"], originalManifestSha256=verified["manifestSha256"],
                   manifestSha256=digest, manifestFileCount=len(files), excludedDirectories=sorted(EXCLUDE),
                   verifiedPublisherIdentity=False, physicalHumanAcceptance=False)
    required = {"VirtualCharacterRender_Data/" + suffix for suffix in (
        "Plugins/x86_64/mediapipe_c.dll", "StreamingAssets/VCR/Models/holistic_landmarker.bytes",
        "StreamingAssets/VCR/Models/face_landmarker_v2_with_blendshapes.bytes")}
    if not required.issubset({f["path"] for f in files if f["size"] > 0}):
        raise ValueError("Missing MediaPipe runtime or models")
    output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(archive) as source, ZipFile(output, "x", ZIP_DEFLATED, compresslevel=4) as kit:
        for item in files:
            content = source.read(item["path"])
            if hashlib.sha256(content).hexdigest() != item["sha256"]:
                raise ValueError(item["path"])
            kit.writestr("Player/" + item["path"], content)
        kit.writestr("Manifest/windows.payload-sha256.json", data)
        kit.writestr("Manifest/download-receipt.json", json.dumps(receipt, indent=2))
        for name in ("windows.sha256", "windows.source-sha", "build-evidence.txt"):
            kit.write(folder / name, "Manifest/" + name)
        for name in ("inspect-p1-physical-evidence", "inspect-p1-windows-webcam-evidence",
                     "run-p1-player", "run-p1-windows-webcam-validation", "verify-p1-player-payload"):
            kit.write(TOOLS / (name + ".ps1"), "Tools/" + name + ".ps1")
        kit.write(TOOLS / "start-p1-webcam.ps1", "Tools/start-p1-webcam.ps1")
        kit.writestr("시작하기.cmd", (
            '@echo off\r\npushd "%~dp0" || exit /b 1\r\n'
            'powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\\Tools\\start-p1-webcam.ps1" '
            f'-Source {sha} -ManifestHash {digest}\r\n'
            'set "rc=%errorlevel%"\r\npopd\r\npause\r\nexit /b %rc%\r\n'))
        kit.writestr("검증안내.txt", (TOOLS / "webcam-guide-ko.txt").read_text(encoding="utf-8").encode("utf-8-sig"))
        kit.writestr("TestAssets/VRM.txt", "Optional: put your .vrm files here.")
    print(output, VERIFY["hash_file"](output), len(files), "Player files")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root", type=Path)
    cli.add_argument("output", type=Path)
    cli.add_argument("run", type=int)
    cli.add_argument("sha")
    args = cli.parse_args()
    package(args.root, args.output, args.run, args.sha)
