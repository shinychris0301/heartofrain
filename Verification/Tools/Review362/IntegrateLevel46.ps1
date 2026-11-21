$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L046.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level46_EmeraldCabinet362.json'
$priorHash='2f9ddcafb880d02061abe988eaa62aa92b06671ea181296476c60c2814905be8'
$candidateHash='25bb30cd916e9f35d18f8066f5aba79865b9f72d49ffe13d3e299146720373ec'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 46 source changed since preflight'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels362\C01_L046.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 46 is not retained for saved attempts'}
$binding=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels362\Graphics.json') -Raw|ConvertFrom-Json
if(@($binding.entries).Count -ne 1 -or $binding.entries[0].config -ne $priorHash -or
   $binding.entries[0].width -ne 606 -or $binding.entries[0].height -ne 606){throw 'Prior Level 46 artwork binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L046.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 46 candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review362\Level46Preflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL46_PREFLIGHT' -or $model.openingMoves -ne 24 -or
   $model.openingBulbs -ne 36 -or $model.openingEmeralds -ne 2 -or $model.openingVacant -ne 0 -or
   $model.bestBulbs -ne 0 -or $model.bestEmeralds -ne 0 -or $model.bestVacant -ne 0 -or
   @($model.path).Count -ne 15){throw 'Unity model gate has not passed'}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review362\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -ne 1){throw 'Exactly one Android report required'}
$device=Get-Content -LiteralPath $devices[0] -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL46_ANDROID' -or $device.openingMoves -ne 24 -or
   $device.openingBulbs -ne 36 -or $device.openingEmeralds -ne 2 -or $device.openingBodies -ne 56 -or
   $device.openingVacant -ne 0 -or $device.acceptedActions -ne 15 -or $device.terminalMoves -ne 9 -or
   $device.terminalBulbs -ne 0 -or $device.terminalEmeralds -ne 0 -or $device.terminalVacant -ne 0 -or
   $device.errors -ne 0 -or $device.exceptions -ne 0){throw 'Android gameplay gate has not passed'}
$apk='E:\HOTR_BuildTemp\Review362\Level46Preview362.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review362\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration362' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review362 reference-informed Level 46 emerald/cabinet candidate; not active',
    'Review362 integrated reference-informed Level 46 emerald/cabinet board').Replace(
    'Reference-informed opening only; model, Android and human difficulty pending.',
    'Reference-informed opening; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. Retained opening shows',
    'Integrated local adaptation. Retained opening shows').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; native first combo and human difficulty need review',
    'Unity model and isolated realme checked route; native effect parity and human difficulty unverified')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){throw 'Candidate integration marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 46; retained prior attempt $priorHash; active $(Hash $level)"
