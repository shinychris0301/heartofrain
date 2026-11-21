$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L020.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level20_ThreePhaseSafe329.json'
$legacy = Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L020.json'
$manifest = Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json'
$device = Join-Path $root 'Verification\Evidence\Review329\Realme\Review329_DeviceChecks.json'
$priorHash = 'b156b9de2882ea23a03d111956f3765bd21ce9b2cb13fe7b1e895c29bb3d14de'
$candidateHash = '8a2de6cf4414a8335d6f93df1e037cc0000ac5041e428cc9c0c78bd19fbac69b'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $legacy) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) {
    throw 'Level 20 changed since the phone preview or its historical source is missing'
}
$graphics = (Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json).entries[19]
if ($graphics.level -ne 20 -or $graphics.config -ne $priorHash -or $graphics.width -ne 606 -or $graphics.height -ne 734) {
    throw 'Historical Level 20 graphics binding differs'
}
foreach ($kind in @('surface','mask')) {
    $art = Join-Path $assets ('M48\Resources\' + $graphics.$kind.Replace('/','\') + '.png')
    if ((Hash $art) -ne $graphics.($kind + 'SHA256')) { throw "Historical Level 20 $kind differs" }
}
$report = Get-Content -LiteralPath $device -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL20_ANDROID' -or $report.device -notlike 'realme*' -or
    $report.acceptedActions -ne 16 -or $report.terminalVacant -ne 0 -or
    $report.terminalGhosts -ne 0 -or $report.terminalCoins -ne 0 -or
    $report.terminalViolets -ne 0 -or $report.terminalFloor -ne 0 -or
    $report.errors -ne 0 -or $report.exceptions -ne 0 -or
    -not $report.sawYellow -or -not $report.sawGreen -or -not $report.sawSafeOpen) {
    throw 'Realme gameplay gate has not passed'
}
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash $level) -ne $candidateHash) { throw 'Activated Level 20 hash mismatch' }
Write-Output "Integrated local Level 20; original remains hash-bound in HOTR_LegacyLevels117: $priorHash"
