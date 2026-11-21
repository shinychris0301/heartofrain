$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L038.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level38_CrateCabinetFloor353.json'
$priorHash='b6be3c9380ed806f12d7f42021ad3420634677255b0e12d12dd25516a143038d'
$candidateHash='d5885b073ab583f00258245a71be823d063ce15acffd800eca8c9cbce3d06759'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 38 source changed since preflight'}
$original=Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L038.json'
if((Hash $original) -ne $priorHash){throw 'Original Level 38 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$binding=$graphics.entries|Where-Object level -eq 38
if(@($binding).Count -ne 1 -or $binding.config -ne $priorHash -or
   $binding.width -ne 606 -or $binding.height -ne 734){throw 'Original Level 38 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L038.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 38 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review353\Level38Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL38_CANDIDATE' -or @($model.path).Count -ne 16 -or
   $model.terminalMoves -ne 11 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review353\LDPlayer\Review353_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL38_ANDROID' -or $device.openingMoves -ne 27 -or
   $device.openingCrates -ne 40 -or $device.openingBulbs -ne 20 -or $device.openingFloor -ne 95 -or
   $device.openingCabinets -ne 5 -or $device.openingBombs -ne 5 -or $device.openingVacant -ne 4 -or
   $device.acceptedActions -ne 16 -or $device.terminalMoves -ne 11 -or
   $device.terminalCrates -ne 0 -or $device.terminalBulbs -ne 0 -or $device.terminalFloor -ne 0 -or
   $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or $device.exceptions -ne 0 -or
   -not $device.sawCrateClear -or -not $device.sawCabinetDamage -or
   -not $device.sawCabinetClear -or -not $device.sawFloorSpread){throw 'LDPlayer route has not passed'}
$apk='E:\HOTR_BuildTemp\Review353\Level38Preview353Corrected.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review353\BuildCorrected\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration353' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Corrected Android build receipt differs'}
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review353 reference-informed Level 38 crate, cabinet and spreading floor candidate; not active',
    'Review353 integrated reference-informed Level 38 crate, cabinet and spreading floor board').Replace(
    'Candidate only. Native opening:', 'Integrated local adaptation. Native opening:')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 38; retained original attempt $priorHash; active $(Hash $level)"
