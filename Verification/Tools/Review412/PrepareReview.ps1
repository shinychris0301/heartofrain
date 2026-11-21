$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review412';$utf8=[Text.UTF8Encoding]::new($false)
New-Item -ItemType Directory -Force -Path $out,'E:\HOTR_BuildTemp\Review412\Temp',(Join-Path $out 'Reference')|Out-Null
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild411.cs','RunNative.ps1','ExtractReference.ps1')){
 $text=[IO.File]::ReadAllText((Join-Path $root ('Verification\Tools\Review411\'+$name))).Replace('411','412').Replace('Level 6','Level 7').Replace('LEVEL6','LEVEL7').Replace('L006','L007').Replace('LevelSixCrateFloor412Verification','LevelSevenViolet412Verification')
 if($name -eq 'BuildDeviceReview.ps1'){$text=$text.Replace('level=6;seed=268','level=7;seed=802403').Replace("'Resources\HOTR_LegacyLevels412'","'Resources\HOTR_LegacyLevels411'")}
 if($name -eq 'ExtractReference.ps1'){
  $text=$text.Replace('AfterRocket.png','AfterSecond.png').Replace('RocketActivation','SecondMatch')
  $text=[regex]::Replace($text,'(?m)^\$visual=.*$','$visual=[pscustomobject]@{image=''AfterFirst.png'';moves=29;violets=60;clearedBottomLeftCells=@(@(3,3),@(4,3),@(5,3));review=''Three adjacent Violet beds are removed and refilled after the first bottom-row match. Later hidden policies are qualified separately.''}')
 }
 if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $name.Replace('411','412')))){[IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('411','412')),$text,$utf8)}
}
$collect=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review406\CollectDevice.ps1')).Replace('406','412').Replace('Level 4','Level 7').Replace('LEVEL4','LEVEL7');[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'CollectDevice.ps1'),$collect,$utf8)
Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402\L007_Route.json') -Destination (Join-Path $out 'CheckedRoute.json')
$r=Get-Content (Join-Path $root 'Verification\Evidence\MatchVillains237\ADBBlueStacks\NativeCampaign\Levels\L007.json') -Raw|ConvertFrom-Json
$expected=@(60,57,56,53)
$moves=@(for($n=0;$n -lt $r.accepted_actions.Count;$n++){$a=$r.accepted_actions[$n];$v=$a.values;[pscustomobject]@{kind=$(if($a.action -eq 'tap'){'tap'}else{'swap'});ax=[int][math]::Round(($v[0]-90)/90);ay=9-[int][math]::Round(($v[1]-460)/90);bx=$(if($v.Count -ge 4){[int][math]::Round(($v[2]-90)/90)}else{0});by=$(if($v.Count -ge 4){9-[int][math]::Round(($v[3]-460)/90)}else{0});expectedMoves=[int]$a.after.moves;expectedViolets=$(if($n -lt $expected.Count){$expected[$n]}else{-1});label=$a.label}})
[IO.File]::WriteAllText((Join-Path $out 'ReferenceMoves.json'),([pscustomobject]@{path=$moves}|ConvertTo-Json -Depth 8),$utf8)
$progress=Get-Content (Join-Path $root 'Verification\Evidence\GoldenHeart\Review411\LevelReviewProgress.json') -Raw|ConvertFrom-Json;$progress.levels[5].status='OWNER_APPROVED';$progress.levels[5].report='../Review411/Comparison.html';$progress.levels[6].status='IN_REVIEW';$progress.levels[6].report='Comparison.html';[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 7),$utf8)
[IO.File]::WriteAllText((Join-Path $out 'AutoMode.txt'),'auto',$utf8);[IO.File]::WriteAllText((Join-Path $out 'ManualMode.txt'),'manual',$utf8)
$level=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L007.json';[pscustomobject]@{scope='Current Level 7 data before review; no gameplay/data/art change planned';sha256=(Get-FileHash -LiteralPath $level).Hash}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'Baseline.json') -Encoding UTF8
'Prepared Level 7 review tools and reference ledger; no runtime/data/art changes.'
