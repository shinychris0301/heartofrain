$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review362\Level46Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL46_PREFLIGHT' -or $report.bestBulbs -ne 0 -or $report.bestEmeralds -ne 0 -or $report.bestVacant -ne 0){throw 'Level 46 model route must pass first'}
if(-not (Test-Path -LiteralPath $target)){throw 'Isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level46_EmeraldCabinet362.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L046.json') -Force
$review=Join-Path $target 'Verification\Review264'
$text=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review360\Level44DeviceHarness360.cs.txt'))
$moves=@($report.path|ForEach-Object{if($_.kind -notin @('swap','tap')){throw "Unsupported move $($_.kind)"};'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'})
if(-not $text.Contains('// PATH_FROM_MODEL_REPORT')){throw 'Harness path marker missing'}
$text=$text.Replace('// PATH_FROM_MODEL_REPORT',($moves -join "`n            "))
$text=$text.Replace('Level44DeviceHarness360','Level46DeviceHarness362').Replace('Level 44','Level 46').Replace('Review360','Review362').Replace('HOTR360','HOTR362')
$text=$text.Replace('levels[43]','levels[45]').Replace('globalLevel==44','globalLevel==46').Replace('initialLevel=44','initialLevel=46')
$text=$text.Replace('level.rows==10&&level.activeCells.Length==80','level.rows==10&&level.activeCells.Length==90')
$text=$text.Replace('level.initialTiles.Length==2&&level.initialPowerUps.Length==6&&level.movesProposal==19','level.initialTiles.Length==29&&level.initialPowerUps.Length==5&&level.movesProposal==24')
# Reassign the two goal columns without accidentally renaming the new bulbs.
$text=$text.Replace('Bulbs','Emeralds').Replace('bulbs','emeralds').Replace('rainlight','emerald')
$text=$text.Replace('Eggs','Bulbs').Replace('eggs','bulbs').Replace('"egg"','"rainlight"')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="rainlight"&&o.hp==1)==48','level.obstacles.Count(o=>o.family=="emerald"&&o.hp==10)==2')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6','level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==9')
$text=$text.Replace('p.family=="rainlight"||p.family=="cabinet"','p.family=="emerald"||p.family=="cabinet"')
$text=$text.Replace('report.openingMoves==19&&report.openingBulbs==48&&report.openingEmeralds==24&&report.openingBodies==72',
    'report.openingMoves==24&&report.openingBulbs==36&&report.openingEmeralds==2&&report.openingBodies==56')
$text=$text.Replace('terminalMoves==19-CheckedPath.Length','terminalMoves==24-CheckedPath.Length')
$text=$text.Replace('Get("egg_1")','Get("rainlight")').Replace('Egg HUD sprite is unbound','Rainlight HUD sprite is unbound')
$text=$text.Replace('PASS_LEVEL44_ANDROID','PASS_LEVEL46_ANDROID').Replace('FAIL_LEVEL44_ANDROID','FAIL_LEVEL46_ANDROID')
$harness=Join-Path $review 'Level46DeviceHarness362.cs'
[IO.File]::WriteAllText($harness,$text,[Text.UTF8Encoding]::new($false))
$oldGuid='9754a6ee1b8d4165b9cce1f22e361045';$newGuid='9754a6ee1b8d4165b9cce1f22e362046'
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level45DeviceHarness361.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Previous harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Previous scene binding missing'}
[IO.File]::WriteAllText($scene,$sceneText.Replace($oldGuid,$newGuid).Replace('Level45DeviceHarness361','Level46DeviceHarness362'),[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration361') -or -not $build.Contains('HOTR_REVIEW361_APK')){throw 'Unexpected build template'}
[IO.File]::WriteAllText($buildFile,$build.Replace('integration361','integration362').Replace('HOTR_REVIEW361_','HOTR_REVIEW362_').Replace('0.9.186-level45-preview','0.9.187-level46-preview'),[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration361')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content.Replace('integration361','integration362').Replace('HOTR_REVIEW361_BUILD','HOTR_REVIEW362_BUILD'),[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 46 Android preview with $(@($report.path).Count) checked actions"
