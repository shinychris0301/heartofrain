$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L048.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level48_VioletEmeraldFloor364.json'
$priorHash='191bc2caf92c9750fbc14020db140be44066a2f3ca6d9b2f9d15a20332c2a780'
$candidateHash='017d0c1da4cf9fb59da78439d3d4cdbee25e79ae7164503bbcdd98f6503f13e7'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 48 source changed since checks'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels364\C01_L048.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 48 is not retained for saved attempts'}
$binding=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels364\Graphics.json') -Raw|ConvertFrom-Json
if(@($binding.entries).Count -ne 1 -or $binding.entries[0].config -ne $priorHash -or
   $binding.entries[0].width -ne 606 -or $binding.entries[0].height -ne 606){throw 'Prior artwork binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L048.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review364\Level48Preflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL48_PREFLIGHT' -or $model.openingMoves -ne 22 -or
   $model.openingViolets -ne 56 -or $model.openingEmeralds -ne 1 -or $model.openingFloor -ne 89 -or
   $model.openingVacant -ne 0 -or $model.bestViolets -ne 0 -or $model.bestEmeralds -ne 0 -or
   $model.bestFloor -ne 0 -or $model.bestVacant -ne 0 -or @($model.path).Count -ne 11){throw 'Unity model gate has not passed'}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review364\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -ne 1){throw 'Exactly one Android report required'}
$device=Get-Content -LiteralPath $devices[0] -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL48_ANDROID' -or $device.openingMoves -ne 22 -or
   $device.openingViolets -ne 56 -or $device.openingEmeralds -ne 1 -or $device.openingFloor -ne 89 -or
   $device.openingBodies -ne 67 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 11 -or
   $device.terminalMoves -ne 11 -or $device.terminalViolets -ne 0 -or $device.terminalEmeralds -ne 0 -or
   $device.terminalFloor -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0){throw 'Android gameplay gate has not passed'}
$apk='E:\HOTR_BuildTemp\Review364\Level48Preview364.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review364\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration364' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review364 reference-informed Level 48 violet/emerald/floor candidate; not active',
    'Review364 integrated reference-informed Level 48 violet/emerald/floor board').Replace(
    'Reference-informed opening only; model, Android and human difficulty pending.',
    'Reference-informed opening; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. Retained opening shows',
    'Integrated local adaptation. Retained opening shows').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; native effects and human difficulty need review',
    'Unity model and isolated Android checked route; native effect parity and human difficulty unverified')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){throw 'Candidate integration marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 48; retained prior attempt $priorHash; active $(Hash $level)"
