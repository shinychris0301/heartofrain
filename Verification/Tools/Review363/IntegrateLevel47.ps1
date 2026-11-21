$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L047.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level47_CrateSpiritFloor363.json'
$priorHash='d0f18580474223e5d94594d9bb2cb10e0731b57ca4aacb858dba834bb30132e7'
$candidateHash='424d4ea7e4d3dc4c91ca870be6df19e964d3898c8f0dbfe2e39bda8d73728780'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 47 source changed since checks'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels363\C01_L047.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 47 is not retained for saved attempts'}
$binding=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels363\Graphics.json') -Raw|ConvertFrom-Json
if(@($binding.entries).Count -ne 1 -or $binding.entries[0].config -ne $priorHash -or
   $binding.entries[0].width -ne 606 -or $binding.entries[0].height -ne 606){throw 'Prior artwork binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L047.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review363\Level47Preflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL47_PREFLIGHT' -or $model.openingMoves -ne 20 -or
   $model.openingCrates -ne 32 -or $model.openingGhosts -ne 30 -or $model.openingFloor -ne 40 -or
   $model.openingVacant -ne 0 -or $model.bestCrates -ne 0 -or $model.bestGhosts -ne 0 -or
   $model.bestFloor -ne 0 -or $model.bestVacant -ne 0 -or @($model.path).Count -ne 20){throw 'Unity model gate has not passed'}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review363\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -ne 1){throw 'Exactly one Android report required'}
$device=Get-Content -LiteralPath $devices[0] -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL47_ANDROID' -or $device.openingMoves -ne 20 -or
   $device.openingCrates -ne 32 -or $device.openingGhosts -ne 30 -or $device.openingFloor -ne 40 -or
   $device.openingBodies -ne 76 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 20 -or
   $device.terminalMoves -ne 0 -or $device.terminalCrates -ne 0 -or $device.terminalGhosts -ne 0 -or
   $device.terminalFloor -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0){throw 'Android gameplay gate has not passed'}
$apk='E:\HOTR_BuildTemp\Review363\Level47Preview363.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review363\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration363' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review363 reference-informed Level 47 crate/spirit/floor candidate; not active',
    'Review363 integrated reference-informed Level 47 crate/spirit/floor board').Replace(
    'Reference-informed opening only; model, Android and human difficulty pending.',
    'Reference-informed opening; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. Retained opening shows',
    'Integrated local adaptation. Retained opening shows').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; native effect parity and human difficulty need review',
    'Unity model and isolated LDPlayer checked route; native effect parity and human difficulty unverified')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){throw 'Candidate integration marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 47; retained prior attempt $priorHash; active $(Hash $level)"
