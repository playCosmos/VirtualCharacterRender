# Physical acceptance runbook — ready-to-run procedures

Status: **PREPARED, NOT EXECUTED** (2026-12-18). This runbook consolidates the
operator-run physical gates so they can be executed at any time without further
preparation. It never claims an acceptance that has not happened; hosted CI
green is not operator evidence.

Related: `docs/validation/windows-webcam-physical-test.md` (detailed Windows
procedure), `docs/OBS_UI_U1_VALIDATION.md` (manual acceptance checklist),
`docs/U3_AUTHORED_SCENE_ACCEPTANCE.md` (authored-scene handoff), issues #18,
#30, #31 and #41.

## 0. Readiness snapshot at the integrated head

Integrated source: `f533edabab9663f96d8d28d3a9d78eb4ad034374`
(branch `feature/u3-toolkit-only-retirement-20261119`, PR #46 head; contains
the U1 head sync merge, the `.gitignore` hygiene change and this runbook's
branch).

Hosted CI evidence completed on that exact source (2026-12-18):

| Workflow | Run | Result |
| --- | --- | --- |
| Repository validation (incl. U3 audit `--strict-global`) | 50235889438 / 50235882066 | success |
| Unity P0–P13 source-free validation | 50235889527 / 50235882089 | success |
| U1 P1 macOS Player build + native startup smoke | 50235882023 | success |
| U3 Alpha/P11 Windows Player native smoke | 50235882070 | success |
| U3 Alpha/P11 native macOS Player smoke | 50235882063 | success |

Downloadable physical-test artifacts at this source:

- `u1-p1-macos-player-50235882023-1` — P1 workspace macOS Player
  (`macos.zip`, `macos.sha256`, `macos.source-sha`, `build-evidence.txt`).
  **Expires 2026-12-25.**
- `u3-macos-players-50235882063-1` — independent Alpha + P11 macOS Mono
  Player pair with source/SHA sidecars. **Expires 2026-12-25.**
- Windows webcam-kit IL2CPP Player: **completed successfully** as run
  `50244602581` (`u1-p1-windows-il2cpp.yml`, manual dispatch at this head);
  artifact `u1-p1-windows-il2cpp-50244602581-1`. Build evidence confirms
  `scene=P1/U1 backend=IL2CPP build_options=None unity=6000.3.25f1` with
  source SHA `f533edab…` and archive SHA-256 recorded in the sidecars.

**Local verified copies (2026-12-18):** all three physical-test artifacts were
downloaded and checksum-verified against their sidecars at source `f533edab…`
under `D:\Workspace\VCR-Artifacts\`:

```text
VCR-Artifacts/u1-p1-macos/macos.zip                    (sha256 OK, source f533edab)
VCR-Artifacts/u3-alpha-p11-macos/Alpha/macos.zip       (sha256 OK, source f533edab)
VCR-Artifacts/u3-alpha-p11-macos/P11/macos.zip         (sha256 OK, source f533edab)
VCR-Artifacts/u1-p1-windows-il2cpp/p1-il2cpp-artifacts/windows.zip
                                                        (sha256 OK, source f533edab;
                                                         webcam-kit Player + payload manifest)
```

The physical tests can therefore proceed from the local copies even after the
GitHub artifacts expire; keep this directory until acceptance is recorded.
Re-download or re-dispatch only if the local copies are lost or a newer source
must be tested:

```powershell
# Windows P1 IL2CPP (webcam kit Player)
gh workflow run u1-p1-windows-il2cpp.yml --ref feature/u3-toolkit-only-retirement-20261119
# macOS P1 workspace Player
gh workflow run u1-p1-macos-native.yml --ref feature/u3-toolkit-only-retirement-20261119
```

## 1. Windows webcam physical validation (when a webcam PC is available)

Follow `docs/validation/windows-webcam-physical-test.md` end to end. Summary:

1. On the webcam PC, check out this branch and confirm the kit scripts exist:
   `tools/get-p1-windows-il2cpp-artifact.ps1`,
   `tools/run-p1-windows-webcam-validation.ps1`,
   `tools/inspect-p1-windows-webcam-evidence.ps1`.
2. Authenticate GitHub CLI (`gh auth login`) for artifact download.
3. Download the exact-source IL2CPP artifact with the run ID and expected
   source SHA recorded in section 0; the helper verifies ZIP checksum, payload
   manifest and source identity. Do not reuse a stale SHA with a new artifact.
   When running on the PC that already holds the verified local copy
   (`D:\Workspace\VCR-Artifacts\u1-p1-windows-il2cpp\p1-il2cpp-artifacts`,
   run `50244602581`, source `f533edab…`), point the harness at that directory
   instead of re-downloading; its sidecars carry the same provenance.
4. Run `tools/run-p1-windows-webcam-validation.ps1` (pass `-CameraName` when
   several cameras exist). Requirements: Windows camera privacy permission for
   desktop apps, no other app holding the camera, one test participant in view,
   an optional replacement VRM for swap testing.
5. Run `tools/inspect-p1-windows-webcam-evidence.ps1` and review the evidence
   directory. The harness never sets `physicalHumanAcceptance`; a reviewer
   assesses the run separately.

Additional Windows physical items not covered by the webcam kit (from the U1
manual checklist): real mouse-drag edge resize, minimize/maximize/restore,
native Settings interactive Save/Reload flows with confirmations, Korean IME
composition in every text field, 100%/150%/200% DPI and multi-monitor moves,
VRM load/reload/unload/last-model restore against real files, tracking device
enable/disable/recover with persisted settings after restart, transparent
output + click-through reversal + recovery, OBS alpha capture at 720p60/1080p60
(issue #18), and sustained runtime operation (issue #31 soak).

## 2. macOS physical validation (device available; run when ready)

1. On the Apple Silicon Mac, download the same-run artifact pair:

   ```bash
   gh run download 50235882023 -n u1-p1-macos-player-50235882023-1 -R playCosmos/VirtualCharacterRender -D p1-macos
   shasum -a 256 -c p1-macos/macos.sha256   # verify against the recorded digest
   cat p1-macos/macos.source-sha            # must equal f533edab… (or a newer re-dispatch)
   ```

   For Alpha/P11 authored-scene testing use run `50235882063` artifact
   `u3-macos-players-50235882063-1` instead.
2. Launch the P1 Player and execute the manual checklist items that apply to
   macOS: AppKit native Settings window (real title bar, drag, resize,
   Command+Tab behavior, page navigation Model/Tracking/Output/Render), Korean
   IME input and focus order, VRM Browse/load/reload/unload/restore, tracking
   device discovery/configuration/persistence after restart, output
   transparency/click-through/recovery, Retina scaling, and OBS capture if an
   OBS setup exists.
3. Authored-scene acceptance (only when testing real authored scenes rather
   than CI fixtures), from a checkout of this branch with Unity 6000.3.25f1:

   ```bash
   python3 tools/run-u3-authored-scene-acceptance.py \
     --editor "/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity" \
     --project /path/to/VirtualCharacterRender/unity \
     --output "$HOME/VCR-U3-acceptance"
   ```

   Inspect `authored-scene-evidence.json`, `UnityEditor.log` and
   `editor-stdout.log`. A green source or synthetic self-test is not physical
   acceptance. Keep a backup of authored scenes; logs may contain local model
   paths and should not be uploaded publicly.

## 3. Evidence recording conventions

- Store evidence directories outside the repository (or in an ignored path);
  never commit `Player.log` files containing local model paths without review.
- After each physical session, update the status cells of the affected feature
  families in `docs/validation/u1-ui-parity-audit.md` (Implemented → Automated
  → Physical hierarchy; do not inherit Physical from hosted CI).
- Comment on issues #18/#30/#31/#41 with the exact run ID, source SHA and a
  short evidence summary. Mark a gate complete only when its documented
  procedure actually ran on real hardware.
- Timed appearance choreography, real VRM appearance switching and real 2D
  rendering keep their existing deferred status until Unity runtime evidence
  exists (README Status section).

## 4. After physical acceptance passes

1. Re-run the repository validators on the final head:
   `python3 tools/validate-repository-structure.py`,
   `python3 tools/audit-u3-legacy-ui.py --self-test --strict-p1 --strict-global`.
2. Flip PRs #44 → #45 → #46 from Draft to ready for review **in stack order**;
   each merge must keep the next PR's diff coherent (sync lower heads into
   upper ones when they advance).

   Verified 2026-12-18 on the integrated head: a dry-run `git merge-tree` of
   the U1 tip into the U2 branch is **conflict-free**, and the only historical
   stack conflict (U3 ↔ U1 in `P1WorkspaceLayoutValidation.cs`) is already
   resolved inside PR #46's head. The safe sequence is therefore: merge #44,
   retarget and merge #45 into `main`, then retarget and merge #46 — or, since
   #46's head subsumes both lower stages, retarget #46 to `main` and merge it
   alone after the lower PRs are confirmed contained. Do not force-push a
   rewritten stack history over these branches without re-running the full CI
   chain on the rewritten heads.
3. Only then evaluate `main` promotion per the README development baseline;
   signing/notarization and commercial release gates (#28/#29) remain separate.