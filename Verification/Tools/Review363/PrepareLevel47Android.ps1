$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review363\Level47Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL47_PREFLIGHT' -or $report.bestCrates -ne 0 -or $report.bestGhosts -ne 0 -or $report.bestFloor -ne 0 -or $report.bestVacant -ne 0){throw 'Level 47 model route must pass first'}
if(-not (Test-Path -LiteralPath $target)){throw 'Isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level47_CrateSpiritFloor363.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L047.json') -Force
$review=Join-Path $target 'Verification\Review264'
$text=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review360\Level44DeviceHarness360.cs.txt'))
$moves=@($report.path|ForEach-Object{if($_.kind -notin @('swap','tap')){throw "Unsupported move $($_.kind)"};'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'})
if(-not $text.Contains('// PATH_FROM_MODEL_REPORT')){throw 'Harness path marker missing'}
$text=$text.Replace('// PATH_FROM_MODEL_REPORT',($moves -join "`n            "))
$text=$text.Replace('Level44DeviceHarness360','Level47DeviceHarness363').Replace('Level 44','Level 47').Replace('Review360','Review363').Replace('HOTR360','HOTR363')
$text=$text.Replace('levels[43]','levels[46]').Replace('globalLevel==44','globalLevel==47').Replace('initialLevel=44','initialLevel=47')
$text=$text.Replace('level.rows==10&&level.activeCells.Length==80','level.rows==11&&level.activeCells.Length==93')
$text=$text.Replace('level.initialTiles.Length==2&&level.initialPowerUps.Length==6&&level.movesProposal==19','level.initialTiles.Length==12&&level.initialPowerUps.Length==5&&level.movesProposal==20')
$text=$text.Replace('Bulbs','Ghosts').Replace('bulbs','ghosts').Replace('"rainlight"','"ghost"')
$text=$text.Replace('Eggs','Crates').Replace('eggs','crates').Replace('"egg"','"crate"')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="crate"&&o.hp==1)==48','level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==32')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6','level.obstacles.Count(o=>o.family=="ghostbox"&&o.hp==1)==44')
$text=$text.Replace('p.family=="crate"||p.family=="cabinet"','p.family=="crate"||p.family=="ghostbox"')
$text=$text.Replace('report.openingMoves==19&&report.openingCrates==48&&report.openingGhosts==24&&report.openingBodies==72',
    'report.openingMoves==20&&report.openingCrates==32&&report.openingGhosts==30&&report.openingFloor==40&&report.openingBodies==76')
$text=$text.Replace('terminalMoves==19-CheckedPath.Length','terminalMoves==20-CheckedPath.Length')
$text=$text.Replace('Get("egg_1")','Get("crate_1")').Replace('Egg HUD sprite is unbound','Crate HUD sprite is unbound')
$text=$text.Replace('PASS_LEVEL44_ANDROID','PASS_LEVEL47_ANDROID').Replace('FAIL_LEVEL44_ANDROID','FAIL_LEVEL47_ANDROID')
$text=$text.Replace('moves,crates,ghosts,vacant','moves,crates,ghosts,floor,vacant')
$text=$text.Replace('openingMoves,openingCrates,openingGhosts,openingBodies','openingMoves,openingCrates,openingGhosts,openingFloor,openingBodies')
$text=$text.Replace('firstCrates,firstGhosts,terminalMoves,terminalCrates,terminalGhosts,terminalVacant',
    'firstCrates,firstGhosts,firstFloor,terminalMoves,terminalCrates,terminalGhosts,terminalFloor,terminalVacant')
$text=$text.Replace('report.openingGhosts=b.Goals["ghost"];','report.openingGhosts=b.Goals["ghost"];report.openingFloor=b.Goals["floor"];')
$text=$text.Replace('report.firstGhosts=game.Model.Goals["ghost"];','report.firstGhosts=game.Model.Goals["ghost"];report.firstFloor=game.Model.Goals["floor"];')
$text=$text.Replace('report.terminalGhosts=end.Goals["ghost"];','report.terminalGhosts=end.Goals["ghost"];report.terminalFloor=end.Goals["floor"];')
$text=$text.Replace('report.terminalCrates==0&&report.terminalGhosts==0&&report.terminalVacant==0',
    'report.terminalCrates==0&&report.terminalGhosts==0&&report.terminalFloor==0&&report.terminalVacant==0')
$text=$text.Replace('ghosts=b.Goals["ghost"],vacant','ghosts=b.Goals["ghost"],floor=b.Goals["floor"],vacant')
$text=$text.Replace('on LDPlayer;','on the selected Android device;')
$harness=Join-Path $review 'Level47DeviceHarness363.cs'
[IO.File]::WriteAllText($harness,$text,[Text.UTF8Encoding]::new($false))
$oldGuid='9754a6ee1b8d4165b9cce1f22e362046';$newGuid='9754a6ee1b8d4165b9cce1f22e363047'
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level46DeviceHarness362.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Previous harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Previous scene binding missing'}
[IO.File]::WriteAllText($scene,$sceneText.Replace($oldGuid,$newGuid).Replace('Level46DeviceHarness362','Level47DeviceHarness363'),[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration362') -or -not $build.Contains('HOTR_REVIEW362_APK')){throw 'Unexpected build template'}
[IO.File]::WriteAllText($buildFile,$build.Replace('integration362','integration363').Replace('HOTR_REVIEW362_','HOTR_REVIEW363_').Replace('0.9.187-level46-preview','0.9.188-level47-preview'),[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration362')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content.Replace('integration362','integration363').Replace('HOTR_REVIEW362_BUILD','HOTR_REVIEW363_BUILD'),[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 47 Android preview with $(@($report.path).Count) checked actions"
