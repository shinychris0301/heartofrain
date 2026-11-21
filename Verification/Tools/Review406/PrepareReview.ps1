$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$previous=Join-Path $root 'Verification\Tools\Review404';$utf8=[Text.UTF8Encoding]::new($false)
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild404.cs','RunNative.ps1','ExtractReference.ps1')){
 if($name -eq 'ExtractReference.ps1' -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot $name))){continue}
 $text=[IO.File]::ReadAllText((Join-Path $previous $name)).Replace('404','406').Replace('LEVEL2','LEVEL4').Replace('Level 2','Level 4')
 if($name -eq 'BuildDeviceReview.ps1'){$text=$text.Replace('foreach($n in 2..2)','foreach($n in 4..4)')}
 if($name -eq 'CampaignDeviceBuild404.cs'){$text=$text.Replace('PlayerSettings.bundleVersion="0.9.170-review406";','PlayerSettings.bundleVersion="0.9.170-review406";PlayerSettings.productName="Golden Heart - Level 4 Test";')}
 if($name -eq 'RunNative.ps1'){$text=$text.Replace('LevelTwoObstacle406Verification','LevelFourFloor406Verification')}
 if($name -eq 'ExtractReference.ps1'){$text=$text.Replace('L002','L004').Replace('crates=55','unpainted=73').Replace("foreach(`$index in @(0,3))","foreach(`$index in @(0,2))").Replace("else{'Rocket'}","else{'PowerSpread'}").Replace('first-match/Rocket clips','first-match/power-spread clips')}
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('404','406')),$text,$utf8)
}
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review406';New-Item -ItemType Directory -Force -Path $out|Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402\L004_Route.json') -Destination (Join-Path $out 'CheckedRoute.json')
$r=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\MatchVillains237\ADBBlueStacks\NativeCampaign\Levels\L004.json') -Raw|ConvertFrom-Json
$moves=@(foreach($action in $r.accepted_actions){$v=$action.values;$known=$null -ne $action.after.syrup_unpainted;[pscustomobject]@{kind=$(if($action.action -eq 'tap'){'tap'}else{'swap'});ax=[int][math]::Round(($v[0]-90)/90);ay=8-[int][math]::Round(($v[1]-508)/90);bx=$(if($v.Count -ge 4){[int][math]::Round(($v[2]-90)/90)}else{0});by=$(if($v.Count -ge 4){8-[int][math]::Round(($v[3]-508)/90)}else{0});knownGoal=$known;expectedGoal=$(if($known){[int]$action.after.syrup_unpainted}else{-1});expectedMoves=[int]$action.after.moves;label=$action.label}})
[IO.File]::WriteAllText((Join-Path $out 'ReferenceMoves.json'),([pscustomobject]@{path=$moves}|ConvertTo-Json -Depth 5),$utf8)
$progress=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review405\LevelReviewProgress.json') -Raw|ConvertFrom-Json
foreach($n in 1..3){$progress.levels[$n-1].status='OWNER_APPROVED';$progress.levels[$n-1].report='../Review'+(402+$n)+'/Comparison.html'}
$progress.levels[3].status='IN_REVIEW';$progress.levels[3].report='Comparison.html'
[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 5),$utf8)
[IO.File]::WriteAllText((Join-Path $out 'AutoMode.txt'),'auto',$utf8);[IO.File]::WriteAllText((Join-Path $out 'ManualMode.txt'),'manual',$utf8)
'Prepared Level 4 build, references and approval ledger; no live gameplay data changed.'
