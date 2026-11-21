$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L019.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level19_GhostEmerald327.json'
$archive = Join-Path $assets 'Resources\HOTR_LegacyLevels328'
$device = Join-Path $root 'Verification\Evidence\Review328\LDPlayer\Review328_DeviceChecks.json'
$priorHash = '8f4bbd9e1e30e5db9e69841f93f7ff1809a1e0aaa730ead22cfbf475e3ba648d'
$candidateHash = '717c5938edb88a59988a69bada16fa0d6e1d2546007194fcf1a0d4985a6d1fc5'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 19 changed since candidate preflight' }
if (Test-Path -LiteralPath $archive) { throw 'Level 19 archive already exists' }
$report = Get-Content -LiteralPath $device -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL19_ANDROID' -or $report.terminalGhosts -ne 0 -or $report.terminalEmeralds -ne 0 -or $report.terminalVacant -ne 0 -or $report.errors -ne 0) {
    throw 'Level 19 Android gameplay gate has not passed'
}
$manifest = Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw | ConvertFrom-Json
$entry = $manifest.entries | Where-Object level -eq 19
if (@($entry).Count -ne 1 -or $entry.config -ne $priorHash -or $entry.width -ne 606 -or $entry.height -ne 734) { throw 'Previous Level 19 graphics manifest differs' }
$surface = Join-Path $assets ('M48\Resources\' + $entry.surface.Replace('/','\') + '.png')
$mask = Join-Path $assets ('M48\Resources\' + $entry.mask.Replace('/','\') + '.png')
if ((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256) { throw 'Previous Level 19 graphics changed' }
function Meta([string]$template,[string]$destination,[string]$guid) {
    $source = [System.IO.File]::ReadAllText($template)
    if ($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$') { throw "Unexpected meta template $template" }
    $new = [regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: ' + $guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L019.json')
$graphics = [ordered]@{entries=@([ordered]@{
    level=19;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=606;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[System.Text.UTF8Encoding]::new($false))
$template = Join-Path $assets 'Resources\HOTR_LegacyLevels323'
Meta ($template+'.meta') ($archive+'.meta') 'd6e292e1a6d44a50be29f47a328f0019'
Meta (Join-Path $template 'C01_L017.json.meta') (Join-Path $archive 'C01_L019.json.meta') '54860178e4ac4b9491e27d50328f0019'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '228359cd72704acdb964d88a328f0019'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash (Join-Path $archive 'C01_L019.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash) {
    throw 'Level 19 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 19; retained prior attempt $priorHash; active $candidateHash"
