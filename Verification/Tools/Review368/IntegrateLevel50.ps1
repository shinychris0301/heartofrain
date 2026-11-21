$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L050.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level50_EggSafeFloor44Moves368.json'
$priorHash='8a76138b73af1ec992ba3981d9898839c8dcad582fa38a1090510fbc7eea64ba'
$candidateHash='f98cab99c46aec231138286f26d2461cfb7583fb87579ad5ab48c631eeb41ed1'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 50 source changed since checks'}
$saved=Join-Path $assets 'Resources\HOTR_LegacyLevels368\C01_L050.json'
if((Hash $saved) -ne $priorHash){throw 'Prior Level 50 is not retained for saved attempts'}
$binding=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels368\Graphics.json') -Raw|ConvertFrom-Json
if(@($binding.entries).Count -ne 1 -or $binding.entries[0].config -ne $priorHash -or
   $binding.entries[0].width -ne 606 -or $binding.entries[0].height -ne 606){throw 'Prior artwork binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L050.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested candidate differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review368\Level50AssistedPreflight.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL50_PREFLIGHT' -or $model.openingMoves -ne 44 -or
   $model.openingEggs -ne 55 -or $model.openingCoins -ne 12 -or $model.openingBulbs -ne 4 -or
   $model.openingFloor -ne 79 -or $model.openingVacant -ne 0 -or
   $model.bestEggs -ne 0 -or $model.bestCoins -ne 0 -or $model.bestBulbs -ne 0 -or
   $model.bestFloor -ne 0 -or $model.bestVacant -ne 0 -or @($model.path).Count -ne 39){
   throw 'Unity model gate has not passed'
}
$devices=@(@('Phone','LDPlayer')|ForEach-Object{Join-Path $root "Verification\Evidence\Review368\$_\DeviceChecks.json"}|Where-Object{Test-Path -LiteralPath $_})
if($devices.Count -lt 1){throw 'Android report required'}
foreach($file in $devices){
    $device=Get-Content -LiteralPath $file -Raw|ConvertFrom-Json
    if($device.status -ne 'PASS_LEVEL50_ANDROID' -or $device.openingMoves -ne 44 -or
       $device.openingEggs -ne 55 -or $device.openingCoins -ne 12 -or $device.openingBulbs -ne 4 -or
       $device.openingFloor -ne 79 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 39 -or
       $device.terminalMoves -ne 5 -or $device.terminalEggs -ne 0 -or $device.terminalCoins -ne 0 -or
       $device.terminalBulbs -ne 0 -or $device.terminalFloor -ne 0 -or $device.terminalVacant -ne 0 -or
       $device.errors -ne 0 -or $device.exceptions -ne 0 -or -not $device.sawGreen -or
       -not $device.sawBlue -or -not $device.sawSafeOpen -or -not $device.sawCoinsAfterOpen -or
       -not $device.sawCabinetAfterOpen){throw "Android gameplay gate has not passed: $file"}
}
$apk='E:\HOTR_BuildTemp\Review368\Level50Preview368.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review368\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration368' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$text=[IO.File]::ReadAllText($candidate)
$integrated=$text.Replace('Review368 44-move assisted Level 50 playability candidate; not active',
    'Review368 integrated 44-move Level 50 egg, Safe and floor finale').Replace(
    'Inactive Level 50 candidate; 44 moves and four opening powers are explicit balance deviations from the reference 22-move screenshot.',
    'Integrated local Level 50 finale; 44 moves and four opening powers are explicit balance deviations from the reference 22-move screenshot.').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; powered opening differs from native reference',
    'Unity model and isolated Android checked route pass; powered opening differs from native reference').Replace(
    'No active Level 50 data changed.',
    'Active Level 50 uses this checked local board; hosted catalog and signed release remain unchanged.')
if($integrated -eq $text -or $integrated.Contains('candidate; not active') -or $integrated.Contains('DRAFT_NOT_VALIDATED')){
    throw 'Candidate integration marker missing'
}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 50; retained prior attempt $priorHash; active $(Hash $level)"
