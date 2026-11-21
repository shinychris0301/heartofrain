$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L032.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level32_SoilBars344.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels344'
$priorHash='35819bcf51fcdcf3ba5b6593578998be237aa5a71c02e234466e2199eb690471'
$candidateHash='420d653fb3268f2257a1db15d172efad618dbf482688d37e149ea040c60866f8'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 32 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 32 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L032.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 32 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review344\Level32Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL32_SOIL_BARS_CANDIDATE' -or @($model.path).Count -ne 4 -or $model.terminalMoves -ne 14 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
$device=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review344\LDPlayer\Review344_DeviceChecks.json') -Raw|ConvertFrom-Json
if($device.status -ne 'PASS_LEVEL32_ANDROID' -or $device.openingMoves -ne 18 -or $device.openingSoil -ne 36 -or
   $device.openingBars -ne 2 -or $device.openingSeekers -ne 5 -or $device.openingVacant -ne 36 -or
   $device.acceptedActions -ne 4 -or $device.terminalMoves -ne 14 -or $device.terminalSoil -ne 0 -or
   $device.terminalBars -ne 0 -or $device.terminalVacant -ne 0 -or $device.errors -ne 0 -or
   $device.exceptions -ne 0 -or -not $device.sawBarDamage -or -not $device.sawSoilFill -or -not $device.sawSoilClear){
    throw 'LDPlayer Level 32 gameplay route has not passed'
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review344\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review344\Level32Preview344.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration344' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 32
if(@($entry).Count -ne 1 -or $entry.width -ne 606 -or $entry.height -ne 734 -or $entry.config -ne $priorHash){throw 'Historical Level 32 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 32 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 11 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 77){throw 'Previous Level 32 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review344 reference-informed Level 32 bare Soil and twin bar candidate; not active','Review344 integrated reference-informed Level 32 bare Soil and twin bars')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels342'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L032.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=32;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=606;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a3203'
Meta (Join-Path $template 'C01_L030.json.meta') (Join-Path $archive 'C01_L032.json.meta') '76a7767a5f2b4c5e99f80337f06a3204'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a3205'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L032.json')) -ne $priorHash){throw 'Prior Level 32 archive hash mismatch'}
Write-Output "Integrated local Level 32; retained prior attempt $priorHash; active $(Hash $level)"
