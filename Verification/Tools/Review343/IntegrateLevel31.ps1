$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L031.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level31_Soil343.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels343'
$priorHash='48dfb1c8a3ad25f1ada7cc447ae26f73e98cdefabdd43d9f5e2c0319c5f86ea9'
$candidateHash='d1f21ee2db133b89330798b22638b8a30d0bb7e07b9ad5c4debad03e95b5d079'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 31 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 31 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L031.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 31 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review343\Level31Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL31_SOIL_CANDIDATE' -or @($model.path).Count -ne 7 -or $model.terminalMoves -ne 10 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
foreach($deviceName in @('LDPlayer')){
    $device=Get-Content -LiteralPath (Join-Path $root "Verification\Evidence\Review343\$deviceName\Review343_DeviceChecks.json") -Raw|ConvertFrom-Json
    if($device.status -ne 'PASS_LEVEL31_ANDROID' -or $device.openingMoves -ne 17 -or $device.openingSoil -ne 45 -or
       $device.openingSeekers -ne 5 -or $device.openingVacant -ne 0 -or $device.acceptedActions -ne 7 -or
       $device.terminalMoves -ne 10 -or $device.terminalSoil -ne 0 -or $device.terminalVacant -ne 0 -or
       $device.errors -ne 0 -or $device.exceptions -ne 0 -or -not $device.sawSoilClear){
        throw "$deviceName Level 31 gameplay route has not passed"
    }
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review343\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review343\Level31Preview343.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration343' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 31
if(@($entry).Count -ne 1 -or $entry.width -ne 606 -or $entry.height -ne 734 -or $entry.config -ne $priorHash){throw 'Historical Level 31 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 31 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 11 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 77){throw 'Previous Level 31 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review343 reference-informed Level 31 Soil candidate; not active','Review343 integrated reference-informed Level 31 Soil board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels342'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L031.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=31;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=606;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a3103'
Meta (Join-Path $template 'C01_L030.json.meta') (Join-Path $archive 'C01_L031.json.meta') '76a7767a5f2b4c5e99f80337f06a3104'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a3105'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L031.json')) -ne $priorHash){throw 'Prior Level 31 archive hash mismatch'}
Write-Output "Integrated local Level 31; retained prior attempt $priorHash; active $(Hash $level)"
