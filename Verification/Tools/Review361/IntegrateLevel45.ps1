$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L045.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level45_EggLaserFloor361.json'
$priorHash='c328b3ec9a8cba0c9cd6551a187a9abcd5eceb1d759ccbd2fcda97313ee3fd47'
$candidateHash='1a0211ce4db869d74df3e682e65371e34d0e93a4c66445576cc29b743cac4547'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 45 source changed since preflight'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels361\C01_L045.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 45 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels361\Graphics.json') -Raw|ConvertFrom-Json
$binding=@($graphics.entries|Where-Object level -eq 45)
if($binding.Count -ne 1 -or $binding[0].config -ne $priorHash -or $binding[0].width -ne 606 -or $binding[0].height -ne 606){throw 'Prior Level 45 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L045.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 45 candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review361\Level45Preflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL45_PREFLIGHT' -or $model.openingEggs -ne 63 -or $model.openingLasers -ne 2 -or
   $model.openingFloor -ne 81 -or $model.openingVacant -ne 0 -or $model.bestEggs -ne 0 -or
   $model.bestLasers -ne 0 -or $model.bestFloor -ne 0 -or $model.bestVacant -ne 0 -or
   @($model.path).Count -ne 18){throw 'Unity model gate has not passed'}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review361\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -ne 1){throw 'Exactly one Android device report required'}
$device=Get-Content -LiteralPath $devices[0] -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL45_ANDROID' -or $device.openingMoves -ne 20 -or $device.openingEggs -ne 63 -or
   $device.openingLasers -ne 2 -or $device.openingBodies -ne 67 -or $device.openingVacant -ne 0 -or
   $device.acceptedActions -ne 18 -or $device.terminalMoves -ne 2 -or $device.terminalEggs -ne 0 -or
   $device.terminalLasers -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0){throw 'Android gameplay gate has not passed'}
$apk='E:\HOTR_BuildTemp\Review361\Level45Preview361d.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review361\BuildVerified\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration361' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review361 reference-informed Level 45 egg/laser/floor candidate; not active',
    'Review361 integrated reference-informed Level 45 egg/laser/floor board').Replace(
    'Reference-informed opening only; model, Android and human difficulty pending.',
    'Reference-informed opening; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. The retained opening shows',
    'Integrated local adaptation. The retained opening shows').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; native opening geometry and first combo need review',
    'Unity model and isolated Android checked route; native effect parity and human difficulty unverified')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){throw 'Candidate integration marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 45; retained prior attempt $priorHash; active $(Hash $level)"
