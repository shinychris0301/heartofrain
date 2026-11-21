$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L039.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level39_SpiritPillarSoil354.json'
$priorHash='3f4b6f81921fa7a274effffceb61199d22eae6be4a0f16290b3aedc5978afae1'
$candidateHash='90b27ea500237aaf5e2cb99139f6eb374bfc0760ea1a7029781fd0654d63bf06'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 39 source changed since preflight'}
$original=Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L039.json'
if((Hash $original) -ne $priorHash){throw 'Original Level 39 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$binding=$graphics.entries|Where-Object level -eq 39
if(@($binding).Count -ne 1 -or $binding.config -ne $priorHash -or
   $binding.width -ne 606 -or $binding.height -ne 734){throw 'Original Level 39 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L039.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 39 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review354\Level39Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL39_CANDIDATE' -or @($model.path).Count -ne 9 -or
   $model.terminalMoves -ne 16 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review354\LDPlayer\Review354_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL39_ANDROID' -or $device.openingMoves -ne 25 -or
   $device.openingEmeralds -ne 13 -or $device.openingGhosts -ne 42 -or $device.openingSoil -ne 50 -or
   $device.openingBoxes -ne 28 -or $device.openingPillars -ne 13 -or $device.openingBombs -ne 4 -or
   $device.openingVacant -ne 0 -or $device.acceptedActions -ne 9 -or $device.terminalMoves -ne 16 -or
   $device.terminalEmeralds -ne 0 -or $device.terminalGhosts -ne 0 -or $device.terminalSoil -ne 0 -or
   $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or $device.exceptions -ne 0 -or
   -not $device.sawSpiritRelease -or -not $device.sawPillarDamage -or
   -not $device.sawPillarClear -or -not $device.sawSoilClear){throw 'LDPlayer route has not passed'}
$apk='E:\HOTR_BuildTemp\Review354\Level39Preview354Muted.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review354\BuildMuted\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration354' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review354 reference-informed Level 39 Spirit Box, cased pillar and soil candidate; not active',
    'Review354 integrated reference-informed Level 39 Spirit Box, cased pillar and soil board').Replace(
    'Candidate only. Native opening:', 'Integrated local adaptation. Native opening:')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 39; retained original attempt $priorHash; active $(Hash $level)"
