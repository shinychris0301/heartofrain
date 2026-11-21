$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L034.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level34_CrateCabinetSoil348.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels348'
$priorHash='c5e3562225c4a01c6117270ecb7177b991df9cdd85382f29181c1573372b29d5'
$candidateHash='b333eee1e33bdff7f6e4947e12f321a75d7da3521b19f235926092c03d049b41'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 34 changed since preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 34 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L034.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 34 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review348\Level34Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE' -or @($model.path).Count -ne 12 -or
   $model.terminalMoves -ne 14 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review348\LDPlayer\Review348_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL34_ANDROID' -or $device.openingMoves -ne 26 -or $device.openingSoil -ne 24 -or
   $device.openingCrates -ne 24 -or $device.openingBulbs -ne 24 -or $device.openingCabinets -ne 6 -or
   $device.openingSeekers -ne 5 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 12 -or
   $device.terminalMoves -ne 14 -or $device.terminalSoil -ne 0 -or $device.terminalCrates -ne 0 -or
   $device.terminalBulbs -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0 -or -not $device.sawCrateBreak -or -not $device.sawCabinetOpen -or
   -not $device.sawSoilClear){throw 'LDPlayer Level 34 gameplay route has not passed'}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review348\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review348\Level34Preview348.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration348' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 34
if(@($entry).Count -ne 1 -or $entry.width -ne 606 -or $entry.height -ne 734 -or $entry.config -ne $priorHash){throw 'Historical Level 34 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 34 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 11 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 83){throw 'Previous Level 34 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review348 reference-informed Level 34 crate, cabinet and Soil candidate; not active',
    'Review348 integrated reference-informed Level 34 crates, cabinets and Soil')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels342'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L034.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=34;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=606;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a3403'
Meta (Join-Path $template 'C01_L030.json.meta') (Join-Path $archive 'C01_L034.json.meta') '76a7767a5f2b4c5e99f80337f06a3404'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a3405'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L034.json')) -ne $priorHash){throw 'Prior Level 34 archive hash mismatch'}
Write-Output "Integrated local Level 34; retained prior attempt $priorHash; active $(Hash $level)"
