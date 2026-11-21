$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review411';$source=Join-Path $root 'Unity\Assets\HeartOfTheRain';$utf8=[Text.UTF8Encoding]::new($false)
New-Item -ItemType Directory -Force -Path $out,'E:\HOTR_BuildTemp\Review411\Temp',(Join-Path $out 'Reference')|Out-Null
$current=Join-Path $source 'M47\Data\Levels\C01_L006.json';$archive=Join-Path $source 'Resources\HOTR_LegacyLevels411';New-Item -ItemType Directory -Force -Path $archive|Out-Null
$old=Join-Path $archive 'C01_L006.json';if(!(Test-Path -LiteralPath $old)){Copy-Item -LiteralPath $current -Destination $old}
$text=[IO.File]::ReadAllText($current);if($text -notmatch '"floorTransportVersion"'){if($text -notmatch '"globalLevel":  6,'){throw 'Level 6 insertion point changed'};[IO.File]::WriteAllText($current,$text.Replace('"globalLevel":  6,','"globalLevel":  6,'+"`r`n"+'    "floorTransportVersion":  1,'),$utf8)}
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild410.cs','RunNative.ps1','CollectDevice.ps1','ExtractReference.ps1')){
 $content=[IO.File]::ReadAllText((Join-Path $root ('Verification\Tools\Review410\'+$name))).Replace('410','411').Replace('Level 5','Level 6').Replace('LEVEL5','LEVEL6').Replace('L005','L006').Replace('LevelFiveFloor411Verification','LevelSixCrateFloor411Verification')
 if($name -eq 'BuildDeviceReview.ps1'){$content=$content.Replace('level=5;seed=4','level=6;seed=268').Replace("'Resources\HOTR_LegacyLevels411'","'Resources\HOTR_LegacyLevels410','Resources\HOTR_LegacyLevels411'")}
 if($name -eq 'ExtractReference.ps1'){
  $content=$content.Replace('AfterSeeker.png','AfterRocket.png').Replace('FirstSquare','FirstMatch').Replace('SeekerActivation','RocketActivation')
  $content=[regex]::Replace($content,'(?m)^\$visual=.*$','$visual=[pscustomobject]@{image=''AfterFirst.png'';moves=35;crates=36;unpainted=72;review=''Four top crates lose reinforcement without disappearing; lower two covered rows stay empty.''}')
 }
 if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $name.Replace('410','411')))){[IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('410','411')),$content,$utf8)}
}
$progress=Get-Content (Join-Path $root 'Verification\Evidence\GoldenHeart\Review410\LevelReviewProgress.json') -Raw|ConvertFrom-Json
$progress.levels[4].status='OWNER_APPROVED';$progress.levels[4].report='../Review410/Comparison.html';$progress.levels[5].status='IN_REVIEW';$progress.levels[5].report='Comparison.html'
[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 7),$utf8)
[IO.File]::WriteAllText((Join-Path $out 'AutoMode.txt'),'auto',$utf8);[IO.File]::WriteAllText((Join-Path $out 'ManualMode.txt'),'manual',$utf8)
$record=Get-Content (Join-Path $root 'Verification\Evidence\MatchVillains237\ADBBlueStacks\NativeCampaign\Levels\L006.json') -Raw|ConvertFrom-Json
$moves=@(foreach($a in $record.accepted_actions){$v=$a.values;[pscustomobject]@{kind=$(if($a.action -eq 'tap'){'tap'}else{'swap'});ax=[int][math]::Round(($v[0]-90)/90);ay=9-[int][math]::Round(($v[1]-460)/90);bx=$(if($v.Count -ge 4){[int][math]::Round(($v[2]-90)/90)}else{0});by=$(if($v.Count -ge 4){9-[int][math]::Round(($v[3]-460)/90)}else{0});expectedCrates=$(if($null -ne $a.after.crates){[int]$a.after.crates}else{-1});expectedFloor=$(if($null -ne $a.after.syrup_unpainted){[int]$a.after.syrup_unpainted}else{-1});expectedMoves=[int]$a.after.moves;label=$a.label}})
[IO.File]::WriteAllText((Join-Path $out 'ReferenceMoves.json'),([pscustomobject]@{path=$moves}|ConvertTo-Json -Depth 8),$utf8)
'Prepared Level 6; predecessor SHA-256: '+(Get-FileHash -LiteralPath $old).Hash
