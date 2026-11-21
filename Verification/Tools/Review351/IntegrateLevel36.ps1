$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L036.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level36_SpiritCabinetFloor351.json'
$replays=Join-Path $assets 'M48\Resources\HOTR_Playtests\Campaign_Replays.json'
$priorHash='19792b0eec55c914d5a19ab6e0246a206c4bfa0f72942cade894b21191296888'
$candidateHash='b808c5aa83eb3ce9276ae9d71a2ed707b1319f54b0f13392ee403819d3ec1c3b'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 36 source changed since preflight'}
$original=Join-Path $assets 'Resources\HOTR_LegacyLevels117\C01_L036.json'
if((Hash $original) -ne $priorHash){throw 'Original Level 36 is not retained for saved attempts'}
$graphics=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$binding=$graphics.entries|Where-Object level -eq 36
if(@($binding).Count -ne 1 -or $binding.config -ne $priorHash -or
   $binding.width -ne 606 -or $binding.height -ne 734){throw 'Original Level 36 graphics binding differs'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L036.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 36 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review351\Level36Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE' -or @($model.path).Count -ne 26 -or
   $model.terminalMoves -ne 4 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review351\LDPlayer\Review351_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL36_ANDROID' -or $device.openingMoves -ne 30 -or
   $device.openingGhosts -ne 24 -or $device.openingBulbs -ne 40 -or $device.openingFloor -ne 79 -or
   $device.openingBoxes -ne 19 -or $device.openingCabinets -ne 10 -or $device.openingBombs -ne 5 -or
   $device.acceptedActions -ne 26 -or $device.terminalMoves -ne 4 -or
   $device.terminalGhosts -ne 0 -or $device.terminalBulbs -ne 0 -or $device.terminalFloor -ne 0 -or
   $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or $device.exceptions -ne 0 -or
   -not $device.sawSpiritRelease -or -not $device.sawCabinetDamage -or
   -not $device.sawCabinetClear -or -not $device.sawFloorSpread){throw 'LDPlayer route has not passed'}
$apk='E:\HOTR_BuildTemp\Review351\Level36Preview351.apk'
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review351\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration351' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$old=Get-Content -LiteralPath $replays -Raw
$run=($old|ConvertFrom-Json).runs|Where-Object level -eq 36
if(@($run).Count -ne 1 -or @($run.actions).Count -ne 9 -or $run.seed -ne 549760){throw 'Old Level 36 campaign replay differs'}
$newRun=[ordered]@{level=36;seed=35036;budget=30;expectedStatus='Won';actions=@($model.path)}
$newRunJson=$newRun|ConvertTo-Json -Depth 12
$indented=($newRunJson -split "`r?`n"|ForEach-Object{'                 '+$_}) -join "`r`n"
$pattern='(?ms)^                 \{\r?\n                     "level":  36,.*?^                 \},'
$match=[regex]::Match($old,$pattern)
if(-not $match.Success){throw 'Level 36 replay block missing'}
$updated=$old.Substring(0,$match.Index)+$indented+','+$old.Substring($match.Index+$match.Length)
$parsed=$updated|ConvertFrom-Json
$parsed36=$parsed.runs|Where-Object level -eq 36
if(@($parsed.runs).Count -ne 5 -or @($parsed36.actions).Count -ne 26){throw 'New campaign replay is invalid'}
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review351 reference-informed Level 36 spirit, cabinet and spreading floor candidate; not active',
    'Review351 integrated reference-informed Level 36 spirit, cabinet and spreading floor board').Replace(
    'Candidate only. Native opening:', 'Integrated local adaptation. Native opening:')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($replays,$updated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 36; retained original attempt $priorHash; active $(Hash $level)"
