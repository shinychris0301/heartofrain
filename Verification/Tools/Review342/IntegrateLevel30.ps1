$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L030.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level30_LaserCabinet342.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels342'
$priorHash='ac89886181e887b7e06c39ee11604010230b9d72d8d7188e318b0c3b645f9531'
$candidateHash='2959b3902cab5966ebaffd9555b6afb448492be284107b3a7bb32752e8d556b5'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 30 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 30 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L030.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 30 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review342\Level30Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL30_CANDIDATE' -or @($model.path).Count -ne 8 -or $model.terminalMoves -ne 22 -or $model.terminalVacant -ne 0){throw 'Model gate has not passed'}
foreach($deviceName in @('LDPlayer','Realme')){
    $device=Get-Content -LiteralPath (Join-Path $root "Verification\Evidence\Review342\$deviceName\Review342_DeviceChecks.json") -Raw|ConvertFrom-Json
    if($device.status -ne 'PASS_LEVEL30_ANDROID' -or $device.openingMoves -ne 30 -or $device.openingBulbs -ne 16 -or
       $device.openingLasers -ne 2 -or $device.openingCabinets -ne 4 -or $device.openingSeekers -ne 5 -or
       $device.openingVacant -ne 0 -or $device.acceptedActions -ne 8 -or $device.terminalMoves -ne 22 -or
       $device.terminalBulbs -ne 0 -or $device.terminalLasers -ne 0 -or $device.terminalVacant -ne 0 -or
       $device.errors -ne 0 -or $device.exceptions -ne 0 -or -not $device.sawLaserDamage -or -not $device.sawCabinetDamage){
        throw "$deviceName Level 30 gameplay route has not passed"
    }
}
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review342\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review342\Level30Preview342.apk'
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne 'com.heartoftherain.integration342' -or
   $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)){throw 'Android build receipt differs'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 30
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 30 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 30 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 9 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 72){throw 'Previous Level 30 is not the reviewed board'}
$integrated=[IO.File]::ReadAllText($candidate).Replace('Review342 reference-informed Level 30 Laser candidate; not active','Review342 integrated reference-informed Level 30 Laser and cabinet board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels341'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L030.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=30;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a3003'
Meta (Join-Path $template 'C01_L029.json.meta') (Join-Path $archive 'C01_L030.json.meta') '76a7767a5f2b4c5e99f80337f06a3004'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a3005'
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L030.json')) -ne $priorHash){throw 'Prior Level 30 archive hash mismatch'}
Write-Output "Integrated local Level 30; retained prior attempt $priorHash; active $(Hash $level)"
