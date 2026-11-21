$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L041.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level41_Egg356.json'
$priorHash = 'a3edec48ac71a104780130f2350dbf301bc908aec325606aca9b4dfa8d4a545e'
$candidateHash = '5491d18028da31423a420555ca6d78f84267ebd3b620aff4a3bdef59ee05fc33'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }

if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) {
    throw 'Level 41 source changed since preflight'
}
$saved = Join-Path $assets 'Resources\HOTR_LegacyLevels356\C01_L041.json'
if ((Hash $saved) -ne $priorHash) { throw 'Prior Level 41 is not retained for saved attempts' }
$graphics = Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels356\Graphics.json') -Raw | ConvertFrom-Json
$binding = @($graphics.entries | Where-Object level -eq 41)
if ($binding.Count -ne 1 -or $binding[0].config -ne $priorHash -or
    $binding[0].width -ne 606 -or $binding[0].height -ne 606) {
    throw 'Prior Level 41 graphics binding differs'
}
$preview = 'E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L041.json'
if ((Hash $preview) -ne $candidateHash) { throw 'Android-tested Level 41 candidate differs' }
$model = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review356\Level41Preflight.json') -Raw | ConvertFrom-Json
if ($model.status -ne 'PASS_LEVEL41_PREFLIGHT' -or $model.openingEggs -ne 63 -or
    $model.openingVacant -ne 0 -or @($model.path).Count -ne 12 -or
    $model.bestEggs -ne 0 -or $model.bestMoves -ne 6 -or $model.bestVacant -ne 0) {
    throw 'Unity model gate has not passed'
}
$device = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review356\LDPlayer\DeviceChecksC.json') -Raw | ConvertFrom-Json
if ($device.status -ne 'PASS_LEVEL41_ANDROID' -or $device.openingMoves -ne 18 -or
    $device.openingEggs -ne 63 -or $device.openingBodies -ne 63 -or $device.openingVacant -ne 0 -or
    $device.acceptedActions -ne 12 -or $device.terminalMoves -ne 6 -or
    $device.terminalEggs -ne 0 -or $device.terminalVacant -ne 0 -or
    $device.errors -ne 0 -or $device.exceptions -ne 0) {
    throw 'Android gameplay gate has not passed'
}
$apk = 'E:\HOTR_BuildTemp\Review356\Level41Preview356c.apk'
$build = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review356\BuildC\BuildReceipt.json') -Raw | ConvertFrom-Json
if ($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or
    $build.package -ne 'com.heartoftherain.integration356' -or
    $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)) {
    throw 'Android build receipt differs'
}
$source = [IO.File]::ReadAllText($candidate)
$integrated = $source.Replace(
    'Review356 reference-informed Level 41 egg candidate; not active',
    'Review356 integrated reference-informed Level 41 egg board').Replace(
    'Candidate only; native first action',
    'Integrated local adaptation; native first action').Replace(
    'Reference-informed opening, pending model and device validation.',
    'Reference-informed opening; checked model and isolated Android route, with human difficulty still to review.').Replace(
    'Clear the delivery columns and drop each pail through its marked exit.',
    'Match beside eggs or hit them with power-ups to crack each shell.').Replace(
    'DRAFT_NOT_VALIDATED',
    'MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Single bottom fixed obstacle per segment; provisional count rebalance, not playtest approval',
    'Unity model and isolated LDPlayer checked route; human difficulty and exact reference egg rule remain unverified')
if ($integrated -eq $source -or $integrated.Contains('candidate; not active')) {
    throw 'Candidate revision marker missing'
}
[IO.File]::WriteAllText($level, $integrated, [Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 41; retained prior attempt $priorHash; active $(Hash $level)"
