$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L040.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level40_LaserCrateSoil355.json'
$priorHash='4f65c81a5a2f6df82a5958b116961c4431105bc4d0bd782f6a5a05aae2073eee'
$candidateHash='76537a52baa80839a6751bd03b7995b1173120580c28e8bceb72dbd526f36650'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 40 source changed since preflight'}
$original=Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L040.json'
if((Hash $original) -ne $priorHash){throw 'Original Level 40 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$binding=$graphics.entries|Where-Object level -eq 40
if(@($binding).Count -ne 1 -or $binding.config -ne $priorHash -or
   $binding.width -ne 606 -or $binding.height -ne 734){throw 'Original Level 40 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L040.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 40 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review355\Level40Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL40_CANDIDATE' -or @($model.path).Count -ne 9 -or
   $model.terminalMoves -ne 9 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review355\LDPlayer\Review355_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL40_ANDROID' -or $device.openingMoves -ne 18 -or
   $device.openingCrates -ne 28 -or $device.openingLasers -ne 2 -or $device.openingSoil -ne 28 -or
   $device.openingCrateBodies -ne 28 -or $device.openingLaserBodies -ne 2 -or $device.openingOrbs -ne 1 -or
   $device.openingVacant -ne 0 -or $device.acceptedActions -ne 9 -or $device.terminalMoves -ne 9 -or
   $device.terminalCrates -ne 0 -or $device.terminalLasers -ne 0 -or $device.terminalSoil -ne 0 -or
   $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or $device.exceptions -ne 0 -or
   -not $device.sawCrateDamage -or -not $device.sawCrateClear -or
   -not $device.sawLaserDamage -or -not $device.sawLaserClear -or -not $device.sawSoilClear){throw 'LDPlayer route has not passed'}
$apk='E:\HOTR_BuildTemp\Review355\Level40Preview355.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review355\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration355' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review355 reference-informed Level 40 laser, crate and soil candidate; not active',
    'Review355 integrated reference-informed Level 40 laser, crate and soil board').Replace(
    'Candidate only. Native opening:', 'Integrated local adaptation. Native opening:')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 40; retained original attempt $priorHash; active $(Hash $level)"
