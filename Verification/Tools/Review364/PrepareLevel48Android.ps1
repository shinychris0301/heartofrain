$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review364\Level48Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL48_PREFLIGHT' -or $report.bestViolets -ne 0 -or
   $report.bestEmeralds -ne 0 -or $report.bestFloor -ne 0 -or $report.bestVacant -ne 0){throw 'Level 48 model route must pass first'}
if(-not (Test-Path -LiteralPath $target)){throw 'Isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level48_VioletEmeraldFloor364.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L048.json') -Force
$review=Join-Path $target 'Verification\Review264'
$oldGuid='9754a6ee1b8d4165b9cce1f22e363047'
$newGuid='9754a6ee1b8d4165b9cce1f22e364048'
$prior=Join-Path $review 'Level47DeviceHarness363.cs'
$text=[IO.File]::ReadAllText($prior)
$moves=@($report.path|ForEach-Object{if($_.kind -notin @('swap','tap')){throw "Unsupported move $($_.kind)"};'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'})
$path='static readonly Move[] CheckedPath={' + "`n            " + ($moves -join "`n            ") + "`n        };"
$text=[regex]::Replace($text,'static readonly Move\[\] CheckedPath=\{[\s\S]*?\};',$path,1)
$text=$text.Replace('Level47DeviceHarness363','Level48DeviceHarness364').Replace('Level 47','Level 48').Replace('Review363','Review364').Replace('HOTR363','HOTR364')
$text=$text.Replace('levels[46]','levels[47]').Replace('globalLevel==47','globalLevel==48').Replace('initialLevel=47','initialLevel=48')
$text=$text.Replace('level.activeCells.Length==93','level.activeCells.Length==99')
$text=$text.Replace('level.initialTiles.Length==12&&level.initialPowerUps.Length==5&&level.movesProposal==20',
    'level.initialTiles.Length==32&&level.initialPowerUps.Length==0&&level.movesProposal==22')
$text=$text.Replace('Crates','Violets').Replace('crates','violets').Replace('"crate"','"violet"')
$text=$text.Replace('Ghosts','Emeralds').Replace('ghosts','emeralds').Replace('"ghost"','"emerald"')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="violet"&&o.hp==2)==32',
    'level.obstacles.Count(o=>o.family=="violet"&&o.hp==1)==56')
$text=$text.Replace('level.obstacles.Count(o=>o.family=="ghostbox"&&o.hp==1)==44',
    'level.obstacles.Count(o=>o.family=="emerald"&&o.hp==11)==1')
$text=$text.Replace('p.family=="violet"||p.family=="ghostbox"','p.family=="violet"||p.family=="emerald"')
$text=$text.Replace('report.openingMoves==20&&report.openingViolets==32&&report.openingEmeralds==30&&report.openingFloor==40&&report.openingBodies==76',
    'report.openingMoves==22&&report.openingViolets==56&&report.openingEmeralds==1&&report.openingFloor==89&&report.openingBodies==67')
$text=$text.Replace('terminalMoves==20-CheckedPath.Length','terminalMoves==22-CheckedPath.Length')
$text=$text.Replace('Get("crate_1")','Get("violet_1")').Replace('Crate HUD sprite is unbound','Violet HUD sprite is unbound')
$text=$text.Replace('PASS_LEVEL47_ANDROID','PASS_LEVEL48_ANDROID').Replace('FAIL_LEVEL47_ANDROID','FAIL_LEVEL48_ANDROID')
if($text.Contains('Level47') -or $text.Contains('Review363') -or $text.Contains('openingMoves==20')){throw 'Stale Level 47 harness marker'}
$harness=Join-Path $review 'Level48DeviceHarness364.cs'
[IO.File]::WriteAllText($harness,$text,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level47DeviceHarness363.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Prior harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Prior scene binding missing'}
[IO.File]::WriteAllText($scene,$sceneText.Replace($oldGuid,$newGuid).Replace('Level47DeviceHarness363','Level48DeviceHarness364'),[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration363') -or -not $build.Contains('HOTR_REVIEW363_APK')){throw 'Unexpected build template'}
[IO.File]::WriteAllText($buildFile,$build.Replace('integration363','integration364').Replace('HOTR_REVIEW363_','HOTR_REVIEW364_').Replace('0.9.188-level47-preview','0.9.189-level48-preview'),[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration363')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content.Replace('integration363','integration364').Replace('HOTR_REVIEW363_BUILD','HOTR_REVIEW364_BUILD'),[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 48 Android preview with $(@($report.path).Count) checked actions"
