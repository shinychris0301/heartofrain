$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L033.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level33_SpiritSoil345.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels345'
$priorHash='8f561b648fbc22e758fed0d19956abbeba8103ce3fecfb0fb00ad4c8d347483e'
$candidateHash='b8ce77ce5971abbc13846580c6779866fe7b1f0da7bac203e2b8d0b7399bc8a9'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 33 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 33 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L033.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 33 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review345\Level33Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL33_SPIRIT_SOIL_CANDIDATE' -or @($model.path).Count -ne 14 -or $model.terminalMoves -ne 6 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review345\LDPlayer\Review345_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL33_ANDROID' -or $device.openingMoves -ne 20 -or $device.openingSoil -ne 45 -or
   $device.openingGhosts -ne 100 -or $device.openingBoxes -ne 45 -or $device.openingSeekers -ne 5 -or
   $device.openingTnt -ne 1 -or $device.openingVacant -ne 0 -or
   $device.acceptedActions -ne 14 -or $device.terminalMoves -ne 6 -or $device.terminalSoil -ne 0 -or
   $device.terminalGhosts -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0 -or -not $device.sawBoxHit -or -not $device.sawSoilClear -or -not $device.sawBoxRelease){
    throw 'LDPlayer Level 33 gameplay route has not passed'
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review345\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review345\Level33Preview345.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration345' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 33
if(@($entry).Count -ne 1 -or $entry.width -ne 606 -or $entry.height -ne 734 -or $entry.config -ne $priorHash){throw 'Historical Level 33 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 33 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 11 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 83){throw 'Previous Level 33 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review345 reference-informed Level 33 Spirit Box and Soil candidate; not active','Review345 integrated reference-informed Level 33 Spirit Box and Soil')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels342'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L033.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=33;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=606;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a3303'
Meta (Join-Path $template 'C01_L030.json.meta') (Join-Path $archive 'C01_L033.json.meta') '76a7767a5f2b4c5e99f80337f06a3304'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a3305'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L033.json')) -ne $priorHash){throw 'Prior Level 33 archive hash mismatch'}
Write-Output "Integrated local Level 33; retained prior attempt $priorHash; active $(Hash $level)"
