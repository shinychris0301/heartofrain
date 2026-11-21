$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L028.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level28_EmeraldCrateFloor340.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels340'
$replayFile=Join-Path $assets 'M48\Resources\HOTR_Playtests\Campaign_Replays.json'
$priorHash='a7fbf8dd4fc985783e764336cddb344aa3c1bbe94c79d7a8c691aa9ef03ad373'
$candidateHash='42dca15512a5a7e2907de7cdc3912c10bd15ee93cbed8278bae3fbc97a679c70'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 28 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 28 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L028.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 28 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review340\Level28Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL28_CANDIDATE' -or @($model.path).Count -ne 13 -or $model.terminalMoves -ne 13 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review340\Realme\Review340_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL28_ANDROID' -or $device.device -ne 'realme RMX3938' -or
   $device.openingMoves -ne 26 -or $device.openingCrates -ne 10 -or $device.openingEmeralds -ne 8 -or
   $device.openingFloor -ne 68 -or $device.openingPowers -ne 5 -or $device.openingVacant -ne 2 -or
   $device.acceptedActions -ne 13 -or $device.terminalMoves -ne 13 -or
   $device.terminalCrates -ne 0 -or $device.terminalEmeralds -ne 0 -or $device.terminalFloor -ne 0 -or
   $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or $device.exceptions -ne 0 -or
   -not $device.sawRocketClear -or -not $device.sawEmeraldDamage -or -not $device.sawFloorSpread){
    throw 'Realme Level 28 gameplay route has not passed'
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review340\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review340\Level28Preview340.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration340' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 28
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 28 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 28 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 9 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 61){throw 'Previous Level 28 is not the reviewed board'}
$replay=Get-Content -LiteralPath $replayFile -Raw|ConvertFrom-Json
$oldRun=@($replay.runs|Where-Object level -eq 28)
if($oldRun.Count -ne 1 -or $oldRun[0].budget -ne 32){throw 'Prior Level 28 replay differs'}
$newRun=[pscustomobject]@{level=28;seed=58228;budget=26;expectedStatus='Won';actions=@($model.path)}
$newRuns=@($replay.runs|ForEach-Object {if($_.level -eq 28){$newRun}else{$_}})
$replay.runs=$newRuns
$replayBytes=($replay|ConvertTo-Json -Depth 30)+"`n"
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review340 reference-informed Level 28 candidate; not active','Review340 integrated reference-informed Level 28 Emerald, crate and floor board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels338'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L028.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=28;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a2803'
Meta (Join-Path $template 'C01_L027.json.meta') (Join-Path $archive 'C01_L028.json.meta') '76a7767a5f2b4c5e99f80337f06a2804'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a2805'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($replayFile,$replayBytes,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L028.json')) -ne $priorHash){throw 'Prior Level 28 archive hash mismatch'}
Write-Output "Integrated local Level 28; retained prior attempt $priorHash; active $(Hash $level)"
