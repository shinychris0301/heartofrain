$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L029.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level29_CabinetBulbs341.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels341'
$priorHash='7e0767be3ce31eee234b148738e0c7b2b60c2ffb18ed49fef96904a1693483b0'
$candidateHash='e73c90333815628fedc7748ba30ed5b656561cbef6233dfc554dfe2c58b09653'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 29 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 29 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L029.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 29 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review341\Level29Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL29_CANDIDATE' -or @($model.path).Count -ne 16 -or $model.terminalMoves -ne 19 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review341\LDPlayer\Review341_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL29_ANDROID' -or $device.device -ne 'OPPO PJJ110' -or
   $device.openingMoves -ne 35 -or $device.openingBulbs -ne 64 -or $device.openingCabinets -ne 16 -or
   $device.openingSeekers -ne 5 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 16 -or
   $device.terminalMoves -ne 19 -or $device.terminalBulbs -ne 0 -or $device.terminalVacant -ne 0 -or
   $device.errors -ne 0 -or $device.exceptions -ne 0 -or -not $device.sawCabinetDamage){
    throw 'LDPlayer Level 29 gameplay route has not passed'
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review341\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review341\Level29Preview341.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration341' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 29
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 29 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 29 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 9 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 73){throw 'Previous Level 29 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review341 reference-informed Level 29 candidate; not active','Review341 integrated reference-informed Level 29 cabinet and bulb board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels340'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L029.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=29;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a2903'
Meta (Join-Path $template 'C01_L028.json.meta') (Join-Path $archive 'C01_L029.json.meta') '76a7767a5f2b4c5e99f80337f06a2904'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a2905'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L029.json')) -ne $priorHash){throw 'Prior Level 29 archive hash mismatch'}
Write-Output "Integrated local Level 29; retained prior attempt $priorHash; active $(Hash $level)"
