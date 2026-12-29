# Synthetic Player only, never access a camera or upload fabricated evidence.
$ErrorActionPreference = 'Stop'
$base = [IO.Path]::GetTempPath()
$root = Join-Path $base ('vcr-kit-test-' + [guid]::NewGuid().ToString('N'))
$player = Join-Path $root 'Mock Player'
$source = 'a' * 40
$archive = 'b' * 64
$manifest = Join-Path $root 'windows.payload-sha256.json'
$exe = Join-Path $player 'VirtualCharacterRender.exe'
$ev = Join-Path $root 'Evidence'
function Get-PnpDevice {
    param([switch]$PresentOnly, $ErrorAction)
    [pscustomobject]@{FriendlyName="Synthetic"; Class="Camera"; Status="OK"; InstanceId="Synthetic"}
}
function Read-Host {
    param($Prompt)
    if ($Prompt -like '*Unity*' -or $Prompt -like '*Enter*Player*') { return '' }
    if ($Prompt -like '*USB*') { return 'na' }
    return 'pass'
}
function Confirm-WebcamStatus([string]$Status) {
    $result = & "$PSScriptRoot\inspect-p1-windows-webcam-evidence.ps1" -EvidenceDirectory $ev -ExpectedSourceSha $source -ReportOnly
    if ($result.status -ne $Status -or $result.physicalHumanAcceptance -ne $false) {
        throw "Expected $Status, got $($result.status) $($result.machineProblems)"
    }
}
New-Item -ItemType Directory -Path $player | Out-Null
try {
    Add-Type -OutputAssembly $exe -OutputType ConsoleApplication -TypeDefinition @'
using System;
using System.IO;
class Synthetic {
    static int Main(string[] args) {
        string cycle = "VCR MediaPipe started: device='Synthetic', actual=640x480\n" +
            "VCR tracking/5s: face=4, holistic=1, faceState=Healthy, holisticState=Healthy, faceDrops=0, holisticDrops=0, readbackErrors=0\n" +
            "VCR MediaPipe cleanup step end: WebCamTexture stop (3 ms)\nVCR MediaPipe cleanup completed (4 ms)\n";
        File.WriteAllText(args[Array.IndexOf(args, "-logFile")+1],
            "Synthetic fixture only\nVCR inventory: stage=startup category=module id=application status=started\n" +
            cycle + cycle + "VCR exit: OnApplicationQuit finished\n");
        System.Threading.Thread.Sleep(1100);
        return 0;
    }
}
'@
    foreach ($file in 'GameAssembly.dll','UnityPlayer.dll','VirtualCharacterRender_Data/il2cpp_data/Metadata/global-metadata.dat') {
        New-Item -ItemType File -Path (Join-Path $player $file) -Value 'mock' -Force | Out-Null
    }
    $files = @(Get-ChildItem $player -File -Recurse | ForEach-Object {
        @{path=$_.FullName.Substring($player.Length+1).Replace('\','/');size=$_.Length;sha256=(Get-FileHash $_.FullName).Hash}
    })
    @{format='vcr-p1-payload-sha256-v1';sourceSha=$source;files=$files} | ConvertTo-Json -Depth 5 | Set-Content $manifest
    Set-Content "$root\windows.source-sha" $source
    Set-Content "$root\windows.sha256" "$archive  windows.zip"
    @{schema='vcr-p1-windows-artifact-download-v1';runId=1;attempt=1;sourceSha=$source;conclusion='success'
        workflowName='U1 P1 Windows IL2CPP build and native smoke (manual)';artifactName='u1-p1-windows-il2cpp-1-1'
        physicalHumanAcceptance=$false;verifiedPublisherIdentity=$false;archiveSha256=$archive
        manifestSha256=(Get-FileHash $manifest).Hash} | ConvertTo-Json | Set-Content "$root\download-receipt.json"
    & "$PSScriptRoot\run-p1-windows-webcam-validation.ps1" -ArtifactDirectory $root -ExpectedSourceSha $source -OfflinePlayer $player -EvidenceDirectory $ev -CameraPollSeconds 2
    if (-not (Test-Path "$ev.zip")) { throw 'Missing report archive' }
    Confirm-WebcamStatus COLLECTED_FOR_REVIEW
    $path = "$ev\webcam-session.json"
    $session = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $session.operatorChecklist.reenableRecoveredWithoutRestart = 'not-run'
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus OPERATOR_CHECKLIST_INCOMPLETE
    $session.operatorChecklist.reenableRecoveredWithoutRestart = 'fail'
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus OPERATOR_REPORTED_FAILURE
    $session.operatorChecklist.reenableRecoveredWithoutRestart = 'pass'
    $session.operatorChecklist.usbDisconnectReconnect = 'pass'
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus MACHINE_EVIDENCE_INCOMPLETE
    $session.operatorChecklist.usbDisconnectReconnect = 'not-applicable'
    $session.requestedSoakHours = 4
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus MACHINE_EVIDENCE_INCOMPLETE
    $session.requestedSoakHours = 0
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus COLLECTED_FOR_REVIEW
    $session.expectedUnityCameraName = 'Other'
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus MACHINE_EVIDENCE_INCOMPLETE
    $session.expectedUnityCameraName = 'Synthetic'
    $session | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding UTF8
    Confirm-WebcamStatus COLLECTED_FOR_REVIEW
    Add-Content "$ev\PlayerRun\Player.log" 'modified'
    Confirm-WebcamStatus MACHINE_EVIDENCE_INCOMPLETE
    Write-Host 'Synthetic webcam harness checks passed'
} catch {
    Get-Content "$ev\launcher-errors.txt" -ErrorAction SilentlyContinue | Select-Object -Last 5
    throw
} finally {
    $resolved = (Resolve-Path -LiteralPath $root).Path
    if ($resolved -eq [IO.Path]::GetFullPath($root) -and (Split-Path -Leaf $resolved) -match '^vcr-kit-test-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Force -Recurse
    }
}
