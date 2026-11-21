$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L037.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level37_VioletEmeraldCrate352.json'
$priorHash='b193c998dd81e299004e9746ba29d5a99f7d12fba8f7d22262b131245c15d124'
$candidateHash='524f1ab445aca05ca71bdbfee5dc8819eec4f789adfa9694b0cfc01626e54907'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 37 source changed since preflight'}
$original=Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L037.json'
if((Hash $original) -ne $priorHash){throw 'Original Level 37 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$binding=$graphics.entries|Where-Object level -eq 37
if(@($binding).Count -ne 1 -or $binding.config -ne $priorHash -or
   $binding.width -ne 606 -or $binding.height -ne 734){throw 'Original Level 37 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L037.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 37 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review352\Level37Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL37_CANDIDATE' -or @($model.path).Count -ne 8 -or
   $model.terminalMoves -ne 9 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review352\LDPlayer\Review352_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL37_ANDROID' -or $device.openingMoves -ne 17 -or
   $device.openingCrates -ne 15 -or $device.openingEmeralds -ne 5 -or $device.openingViolets -ne 48 -or
   $device.openingBombs -ne 5 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 8 -or
   $device.terminalMoves -ne 9 -or $device.terminalCrates -ne 0 -or $device.terminalEmeralds -ne 0 -or
   $device.terminalViolets -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0 -or -not $device.sawVioletClear -or -not $device.sawEmeraldShorten -or
   -not $device.sawCrateDamage -or -not $device.sawCrateClear){throw 'LDPlayer route has not passed'}
$apk='E:\HOTR_BuildTemp\Review352\Level37Preview352.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review352\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration352' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review352 reference-informed Level 37 violet, emerald and crate candidate; not active',
    'Review352 integrated reference-informed Level 37 violet, emerald and crate board').Replace(
    'Candidate only. Retained native opening:', 'Integrated local adaptation. Retained native opening:')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 37; retained original attempt $priorHash; active $(Hash $level)"
