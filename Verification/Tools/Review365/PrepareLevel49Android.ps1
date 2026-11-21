$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review365\Level49Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL49_PREFLIGHT' -or $report.bestCrates -ne 0 -or
   $report.bestEggs -ne 0 -or $report.bestFloor -ne 0 -or $report.bestVacant -ne 0){throw 'Level 49 model route must pass first'}
if(-not (Test-Path -LiteralPath $target)){throw 'Isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level49_CrateEggFloor365.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L049.json') -Force
$review=Join-Path $target 'Verification\Review264'
$oldGuid='9754a6ee1b8d4165b9cce1f22e364048'
$newGuid='9754a6ee1b8d4165b9cce1f22e365049'
$prior=Join-Path $review 'Level48DeviceHarness364.cs'
$text=[IO.File]::ReadAllText($prior)
$moves=@($report.path|ForEach-Object{if($_.kind -notin @('swap','tap')){throw "Unsupported move $($_.kind)"};'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'})
$path='static readonly Move[] CheckedPath={' + "`n            " + ($moves -join "`n            ") + "`n        };"
$text=[regex]::Replace($text,'static readonly Move\[\] CheckedPath=\{[\s\S]*?\};',$path,1)
$text=$text.Replace('Level48DeviceHarness364','Level49DeviceHarness365').Replace('Level 48','Level 49').Replace('Review364','Review365').Replace('HOTR364','HOTR365')
$text=$text.Replace('levels[47]','levels[48]').Replace('globalLevel==48','globalLevel==49').Replace('initialLevel=48','initialLevel=49')
$text=$text.Replace('level.activeCells.Length==99','level.activeCells.Length==96')
$text=$text.Replace('level.initialTiles.Length==32&&level.initialPowerUps.Length==0&&level.movesProposal==22',
    'level.initialTiles.Length==25&&level.initialPowerUps.Length==0&&level.movesProposal==31')
$text=$text.Replace('Violets','Crates').Replace('violets','crates').Replace('"violet"','"crate"')
$text=$text.Replace('Emeralds','Eggs').Replace('emeralds','eggs').Replace('"emerald"','"egg"')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="crate"&&o.hp==1)==56',
    'level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==34')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="egg"&&o.hp==11)==1',
    'level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==37')
$text=$text.Replace('report.openingMoves==22&&report.openingCrates==56&&report.openingEggs==1&&report.openingFloor==89&&report.openingBodies==67',
    'report.openingMoves==31&&report.openingCrates==34&&report.openingEggs==37&&report.openingFloor==87&&report.openingBodies==71')
$text=$text.Replace('terminalMoves==22-CheckedPath.Length','terminalMoves==31-CheckedPath.Length')
$text=$text.Replace('Get("violet_1")','Get("crate_1")').Replace('Violet HUD sprite is unbound','Crate HUD sprite is unbound')
$text=$text.Replace('PASS_LEVEL48_ANDROID','PASS_LEVEL49_ANDROID').Replace('FAIL_LEVEL48_ANDROID','FAIL_LEVEL49_ANDROID')
if($text.Contains('Level48') -or $text.Contains('Review364') -or $text.Contains('openingMoves==22')){throw 'Stale Level 48 harness marker'}
$harness=Join-Path $review 'Level49DeviceHarness365.cs'
[IO.File]::WriteAllText($harness,$text,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level48DeviceHarness364.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Prior harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Prior scene binding missing'}
[IO.File]::WriteAllText($scene,$sceneText.Replace($oldGuid,$newGuid).Replace('Level48DeviceHarness364','Level49DeviceHarness365'),[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration364') -or -not $build.Contains('HOTR_REVIEW364_APK')){throw 'Unexpected build template'}
[IO.File]::WriteAllText($buildFile,$build.Replace('integration364','integration365').Replace('HOTR_REVIEW364_','HOTR_REVIEW365_').Replace('0.9.189-level48-preview','0.9.190-level49-preview'),[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration364')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content.Replace('integration364','integration365').Replace('HOTR_REVIEW364_BUILD','HOTR_REVIEW365_BUILD'),[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 49 Android preview with $(@($report.path).Count) checked actions"
