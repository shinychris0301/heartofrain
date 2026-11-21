$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L049.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level49_CrateEggFloor365.json'
$priorHash='cf5a58ec0be3ed806f188e5812210fc4a39805d107a59fcc3d8d2d2ef97c27d3'
$candidateHash='912f4652290b439bb2ade72bd32324906a9ed26f6d263e43eafd7275bc9bc3f4'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 49 source changed since checks'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels365\C01_L049.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 49 is not retained for saved attempts'}
$binding=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels365\Graphics.json') -Raw|ConvertFrom-Json
if(@($binding.entries).Count -ne 1 -or $binding.entries[0].config -ne $priorHash -or
   $binding.entries[0].width -ne 606 -or $binding.entries[0].height -ne 606){throw 'Prior artwork binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L049.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review365\Level49Preflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL49_PREFLIGHT' -or $model.openingMoves -ne 31 -or
   $model.openingCrates -ne 34 -or $model.openingEggs -ne 37 -or $model.openingFloor -ne 87 -or
   $model.openingVacant -ne 0 -or $model.bestCrates -ne 0 -or $model.bestEggs -ne 0 -or
   $model.bestFloor -ne 0 -or $model.bestVacant -ne 0 -or @($model.path).Count -ne 16){throw 'Unity model gate has not passed'}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review365\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -ne 1){throw 'Exactly one Android report required'}
$device=Get-Content -LiteralPath $devices[0] -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL49_ANDROID' -or $device.openingMoves -ne 31 -or
   $device.openingCrates -ne 34 -or $device.openingEggs -ne 37 -or $device.openingFloor -ne 87 -or
   $device.openingBodies -ne 71 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 16 -or
   $device.terminalMoves -ne 15 -or $device.terminalCrates -ne 0 -or $device.terminalEggs -ne 0 -or
   $device.terminalFloor -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0){throw 'Android gameplay gate has not passed'}
$apk='E:\HOTR_BuildTemp\Review365\Level49Preview365.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review365\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration365' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review365 reference-informed Level 49 after-tutorial candidate; not active',
    'Review365 integrated reference-informed Level 49 after-tutorial crate/egg/floor board').Replace(
    'Reference-informed post-tutorial frame only; model, Android and human difficulty pending.',
    'Reference-informed post-tutorial frame; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. Retained reference shows',
    'Integrated local adaptation. Retained reference shows').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; guided native combo and human difficulty unverified',
    'Unity model and isolated Android checked route; guided native combo and human difficulty unverified')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){throw 'Candidate integration marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 49; retained prior attempt $priorHash; active $(Hash $level)"
