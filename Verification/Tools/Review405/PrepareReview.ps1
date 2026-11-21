$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$previous=Join-Path $root 'Verification\Tools\Review404'
$utf8=[Text.UTF8Encoding]::new($false)
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild404.cs','FourTileDeviceReview404.cs','CollectDevice.ps1','RunNative.ps1','ExtractReference.ps1')){
 if($name -eq 'FourTileDeviceReview404.cs' -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'FourTileDeviceReview405.cs'))){continue}
 if($name -eq 'ExtractReference.ps1' -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'ExtractReference.ps1'))){continue}
 if($name -eq 'CollectDevice.ps1' -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'CollectDevice.ps1'))){continue}
 $text=[IO.File]::ReadAllText((Join-Path $previous $name)).Replace('404','405').Replace('LEVEL2','LEVEL3').Replace('Level 2','Level 3')
 if($name -eq 'BuildDeviceReview.ps1'){$text=$text.Replace('foreach($n in 2..2)','foreach($n in 3..3)')}
 if($name -eq 'FourTileDeviceReview404.cs'){$text=$text.Replace('routes.levels[0].level==2','routes.levels[0].level==3').Replace('game.initialLevel=2','game.initialLevel=3').Replace('new[]{2,4,8,12,16}','new[]{2,4,7,11}')}
 if($name -eq 'CollectDevice.ps1'){$text=$text.Replace('level=2;','level=3;')}
 if($name -eq 'RunNative.ps1'){$text=$text.Replace('LevelTwoObstacle405Verification','LevelThreeObstacle405Verification')}
 if($name -eq 'ExtractReference.ps1'){
  $text=$text.Replace('L002','L003').Replace('foreach($index in @(0,3))','foreach($index in @(0,3,4))')
  $text=$text.Replace("`$name=if(`$index -eq 0){'FirstMatch'}else{'Rocket'}","`$name=if(`$index -eq 0){'FirstMatch'}elseif(`$index -eq 3){'ReinforcedContact'}else{'PowerContact'}")
  $text=$text.Replace('crates=55','crates=35').Replace('first-match/Rocket clips','first-match/reinforced-contact clips')
 }
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('404','405')),$text,$utf8)
}
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review405';New-Item -ItemType Directory -Force -Path $out|Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402\L003_Route.json') -Destination (Join-Path $out 'CheckedRoute.json')
$progress=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review404\LevelReviewProgress.json') -Raw|ConvertFrom-Json
$progress.levels[0].report='../Review403/Comparison.html';$progress.levels[1].status='OWNER_APPROVED';$progress.levels[1].report='../Review404/Comparison.html'
$progress.levels[2].status='IN_REVIEW';$progress.levels[2].report='Comparison.html'
[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 5),$utf8)
'Prepared Level 3-only QA build and recorded Level 2 owner approval. Gameplay source is unchanged.'
