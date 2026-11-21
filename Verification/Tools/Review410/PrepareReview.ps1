$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review410';$work='E:\HOTR_BuildTemp\Review410';$source=Join-Path $root 'Unity\Assets\HeartOfTheRain';$utf8=[Text.UTF8Encoding]::new($false)
New-Item -ItemType Directory -Force -Path $out,$work,(Join-Path $work 'Temp'),(Join-Path $out 'Reference')|Out-Null
$current=Join-Path $source 'M47\Data\Levels\C01_L005.json';$archive=Join-Path $source 'Resources\HOTR_LegacyLevels410';New-Item -ItemType Directory -Force -Path $archive|Out-Null
$old=Join-Path $archive 'C01_L005.json';if(!(Test-Path -LiteralPath $old)){Copy-Item -LiteralPath $current -Destination $old}
$data=[IO.File]::ReadAllText($current);if($data -notmatch '"floorTransportVersion"'){if($data -notmatch '"globalLevel":  5,'){throw 'Level 5 insertion point changed'};[IO.File]::WriteAllText($current,$data.Replace('"globalLevel":  5,','"globalLevel":  5,'+"`r`n"+'    "floorTransportVersion":  1,'),$utf8)}
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild409.cs')){
 $text=[IO.File]::ReadAllText((Join-Path $root ('Verification\Tools\Review409\'+$name))).Replace('409','410').Replace('Level 4','Level 5').Replace('LEVEL4','LEVEL5')
 if($name -eq 'BuildDeviceReview.ps1'){$text=$text.Replace('PASS_FLOOR_TRANSPORT410_NATIVE','PASS_LEVEL5_NATIVE410').Replace('level=4;seed=759','level=5;seed=4').Replace("'Resources\HOTR_LegacyLevels410'","'Resources\HOTR_LegacyLevels409','Resources\HOTR_LegacyLevels410'")}
 if($name -eq 'CampaignDeviceBuild409.cs'){$text=$text.Replace('bundleVersionCode=3','bundleVersionCode=1')}
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('409','410')),$text,$utf8)
}
$native=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review406\RunNative.ps1')).Replace('406','410').Replace('LevelFourFloor410Verification','LevelFiveFloor410Verification').Replace('Level 4','Level 5')
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'RunNative.ps1'),$native,$utf8)
$extract=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review406\ExtractReference.ps1')).Replace('406','410').Replace('L004','L005').Replace("name='AfterThird.png';source=`$record.accepted_actions[2].after_evidence","name='AfterSeeker.png';source=`$record.accepted_actions[1].after_evidence").Replace('foreach($index in @(0,2))','foreach($index in @(0,1))').Replace("'FirstMatch'","'FirstSquare'").Replace("'PowerSpread'","'SeekerActivation'")
$extract=[regex]::Replace($extract,'(?m)^\$visual=.*$', '$visual=[pscustomobject]@{image=''AfterFirst.png'';moves=24;unpainted=55;review=''Reference guided square creates Lucky Snitch; child doubling is tutorial text, not an isolated measured count. Local Rain Seeker and later refill parity must be qualified separately.''}')
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'ExtractReference.ps1'),$extract,$utf8)
$collect=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review406\CollectDevice.ps1')).Replace('406','410').Replace('LEVEL4','LEVEL5').Replace('Level 4','Level 5')
if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'CollectDevice.ps1'))){[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'CollectDevice.ps1'),$collect,$utf8)}
$progress=Get-Content (Join-Path $root 'Verification\Evidence\GoldenHeart\Review409\LevelReviewProgress.json') -Raw|ConvertFrom-Json
$progress.levels[3].status='OWNER_APPROVED';$progress.levels[3].report='../Review409/Comparison.html';$progress.levels[4].status='IN_REVIEW';$progress.levels[4].report='Comparison.html'
[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 7),$utf8)
[IO.File]::WriteAllText((Join-Path $out 'AutoMode.txt'),'auto',$utf8);[IO.File]::WriteAllText((Join-Path $out 'ManualMode.txt'),'manual',$utf8)
$r=Get-Content (Join-Path $root 'Verification\Evidence\MatchVillains237\ADBBlueStacks\NativeCampaign\Levels\L005.json') -Raw|ConvertFrom-Json
$moves=@(foreach($action in $r.accepted_actions){$v=$action.values;$known=$null -ne $action.after.syrup_unpainted;[pscustomobject]@{kind=$(if($action.action -eq 'tap'){'tap'}else{'swap'});ax=[int][math]::Round(($v[0]-90)/90);ay=10-[int][math]::Round(($v[1]-418)/90);bx=$(if($v.Count -ge 4){[int][math]::Round(($v[2]-90)/90)}else{0});by=$(if($v.Count -ge 4){10-[int][math]::Round(($v[3]-418)/90)}else{0});knownGoal=$known;expectedGoal=$(if($known){[int]$action.after.syrup_unpainted}else{-1});expectedMoves=[int]$action.after.moves;label=$action.label}})
[IO.File]::WriteAllText((Join-Path $out 'ReferenceMoves.json'),([pscustomobject]@{path=$moves}|ConvertTo-Json -Depth 7),$utf8)
'Prepared Level 5 review; predecessor SHA-256: '+(Get-FileHash -LiteralPath $old).Hash
