param([Parameter(Mandatory)][string]$Source, [Parameter(Mandatory)][string]$ManifestHash,
      [switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$manifest = Join-Path $root 'Manifest\windows.payload-sha256.json'
if ((Get-FileHash -LiteralPath $manifest).Hash -ine $ManifestHash) { throw '패키지 파일 목록이 변경되었습니다.' }
$player = Join-Path $root 'Player'
if ($VerifyOnly) {
    & "$PSScriptRoot\verify-p1-player-payload.ps1" -PlayerDirectory $player -ManifestFile $manifest -ExpectedSourceSha $Source
    return
}
Write-Host 'Windows 웹캠 검증 | 기본은 짧은 장치 검사입니다. 검증안내.txt를 먼저 읽어 주세요.'
$mode = Read-Host '기본 검사 Enter / 4시간 검사 4 / 종료 Q'
if ($mode -eq 'q') { return }
if ($mode -notin @('', '4')) { throw 'Enter 또는 4를 입력하세요.' }
$options = @{
    ExpectedSourceSha = $Source
    ArtifactDirectory = Join-Path $root 'Manifest'
    OfflinePlayer = $player
    SoakHours = [int]$mode
    EvidenceDirectory = Join-Path $root ('Evidence\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
}
$models = @(Get-ChildItem -LiteralPath (Join-Path $root 'TestAssets') -Filter '*.vrm' -File | Sort-Object Name)
if ($models.Count) {
    foreach ($model in $models) { Write-Host $model.Name }
    if ((Read-Host '첫 VRM으로 시작하고 두 번째가 있으면 교체도 확인할까요? Y / 기본 Enter 건너뛰기') -eq 'y') {
        $options.InitialVrm = $models[0].FullName
        if ($models.Count -gt 1) { $options.ReplacementVrm = $models[1].FullName }
    }
}
& "$PSScriptRoot\run-p1-windows-webcam-validation.ps1" @options
