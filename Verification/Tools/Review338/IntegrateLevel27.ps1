$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L027.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level27_SpiritViolet338.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels338'
$device=Join-Path $root 'Verification\Evidence\Review338\Realme\DeviceChecks.json'
$finalEmulator=Join-Path $root 'Verification\Evidence\Review338\LDPlayerE\DeviceChecks.json'
$finalBuild=Join-Path $root 'Verification\Evidence\Review338\Builde\BuildReceipt.json'
$finalPhone=Join-Path $root 'Verification\Evidence\Review338\RealmeFinal\DeviceChecks.json'
$phoneBuild=Join-Path $root 'Verification\Evidence\Review338\Buildi\BuildReceipt.json'
$priorHash='e720a8ede56951421e257fd496163e3dc8580628dc260734af59a2b413ecf838'
$candidateHash='87ddb18d5c2d14562bf67a9e5944be7cf31a57fcd30055457f843a28313c5d39'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 27 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 27 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L027.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 27 candidate hash differs'}
$model=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review338\Level27Candidate.json') -Raw|ConvertFrom-Json
if($model.status -ne 'PASS_LEVEL27_CANDIDATE' -or $model.bestActions -ne 11 -or $model.bestGhosts -ne 0 -or $model.bestViolets -ne 0){throw 'Model gate has not passed'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL27_ANDROID' -or $report.device -ne 'realme RMX3938' -or
   $report.openingMoves -ne 21 -or $report.openingGhosts -ne 45 -or $report.openingViolets -ne 54 -or
   $report.openingBoxes -ne 14 -or $report.openingVacant -ne 0 -or
   $report.acceptedActions -ne 11 -or $report.terminalMoves -ne 10 -or $report.terminalGhosts -ne 0 -or
   $report.terminalViolets -ne 0 -or $report.terminalVacant -ne 0 -or
   $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawGhostRelease -or -not $report.sawVioletClear){
    throw 'Realme Level 27 gameplay route has not passed'
}
$emulator=Get-Content -LiteralPath $finalEmulator -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath $finalBuild -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.apkSha256 -ne
   '7d5fc8d7a423a77cb1097d962e43099a2430235379f1650f909817852cf1fa31' -or
   $emulator.status -ne 'PASS_LEVEL27_ANDROID' -or $emulator.device -ne 'OPPO PJJ110' -or
   $emulator.openingMoves -ne 21 -or $emulator.openingGhosts -ne 45 -or $emulator.openingViolets -ne 54 -or
   $emulator.openingVacant -ne 0 -or $emulator.acceptedActions -ne 11 -or
   $emulator.terminalGhosts -ne 0 -or $emulator.terminalViolets -ne 0 -or $emulator.terminalVacant -ne 0 -or
   $emulator.errors -ne 0 -or $emulator.exceptions -ne 0 -or
   -not $emulator.seekerAccepted -or -not $emulator.seekerSettled -or
   $emulator.seekerFlightCaptures -lt 2 -or $emulator.seekerMovesAfter -ne 20 -or $emulator.seekerVacantAfter -ne 0){
    throw 'Final LDPlayer Level 27 and bounded Rain Seeker gate has not passed'
}
$bounds=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review339\SeekerBounds.json') -Raw|ConvertFrom-Json
if($bounds.status -ne 'PASS_SEEKER_BOUNDS339' -or $bounds.checks -lt 239 -or -not $bounds.fallingDebrisClipped){
    throw 'Seeker and debris bounds gate has not passed'
}
$phone=Get-Content -LiteralPath $finalPhone -Raw|ConvertFrom-Json
$phoneReceipt=Get-Content -LiteralPath $phoneBuild -Raw|ConvertFrom-Json
if($phoneReceipt.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $phoneReceipt.apkSha256 -ne
   '88ec2115f7c24601dc28fd689151464236623c2621b3d275d7cd68b681eab640' -or
   $phone.status -ne 'PASS_LEVEL27_ANDROID' -or $phone.device -ne 'realme RMX3938' -or
   $phone.acceptedActions -ne 11 -or $phone.terminalGhosts -ne 0 -or
   $phone.terminalViolets -ne 0 -or $phone.terminalVacant -ne 0 -or
   $phone.errors -ne 0 -or $phone.exceptions -ne 0 -or
   -not $phone.seekerAccepted -or -not $phone.seekerSettled -or
   $phone.seekerFlightCaptures -lt 2 -or $phone.seekerVacantAfter -ne 0){
    throw 'Final realme Level 27, Seeker and HUD reload gate has not passed'
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 27
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 27 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 27 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 9 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 65){throw 'Previous Level 27 is not the reviewed board'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels337'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L027.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=27;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a2703'
Meta (Join-Path $template 'C01_L026.json.meta') (Join-Path $archive 'C01_L027.json.meta') '76a7767a5f2b4c5e99f80337f06a2704'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a2705'
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review338 reference-informed Level 27 candidate; not active',
    'Review338 integrated reference-informed Level 27 Spirit Box and violet board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
$integrated=$integrated.Replace('"introducesVariant":  "moss_regrowth"','"introducesVariant":  null')
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L027.json')) -ne $priorHash){throw 'Prior Level 27 archive hash mismatch'}
Write-Output "Integrated local Level 27; retained prior attempt $priorHash; active $(Hash $level)"
