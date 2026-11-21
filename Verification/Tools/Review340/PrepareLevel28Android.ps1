$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not(Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review340\Level28Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL28_CANDIDATE' -or @($report.path).Count -ne 13 -or $report.terminalMoves -ne 13){throw 'Level 28 candidate route has not passed'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\GameplayHUD.cs','M46\Runtime\BoardPresentation.cs','M46\Runtime\M46AtlasBank.cs','M48\Runtime\AdvancedObstaclePresentationPure.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level28_EmeraldCrateFloor340.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L028.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review337\Level26DeviceHarness337.cs.txt'))
function ReplaceOnce([string]$find,[string]$replace){
    if(-not $script:template.Contains($find)){throw "Android harness marker missing: $find"}
    $script:template=$script:template.Replace($find,$replace)
}
ReplaceOnce 'Level26DeviceHarness337' 'Level28DeviceHarness340'
ReplaceOnce 'Level 26' 'Level 28'
ReplaceOnce 'Review337_' 'Review340_'
ReplaceOnce 'Review337 ' 'Review340 '
ReplaceOnce 'HOTR337 REPORT' 'HOTR340 REPORT'
ReplaceOnce 'PASS_LEVEL26_ANDROID' 'PASS_LEVEL28_ANDROID'
ReplaceOnce 'FAIL_LEVEL26_ANDROID' 'FAIL_LEVEL28_ANDROID'
ReplaceOnce 'Path.Length==18' 'Path.Length==13'
ReplaceOnce 'levels[25]' 'levels[27]'
ReplaceOnce 'level.globalLevel==26&&level.columns==9&&level.rows==11&&level.activeCells.Length==99&&' 'level.globalLevel==28&&level.columns==9&&level.rows==10&&level.activeCells.Length==70&&'
ReplaceOnce 'level.initialPowerUps.Length==6&&level.obstacles.Count(o=>o.family=="crate")==39&&' 'level.initialPowerUps.Length==5&&level.obstacles.Count(o=>o.family=="crate")==10&&'
ReplaceOnce 'level.obstacles.Count(o=>o.family=="emerald")==6&&level.movesProposal==21' 'level.obstacles.Count(o=>o.family=="emerald")==8&&level.movesProposal==26'
ReplaceOnce 'game.initialLevel=26' 'game.initialLevel=28'
ReplaceOnce 'report.openingMoves==21&&report.openingCrates==39&&report.openingEmeralds==6&&' 'report.openingMoves==26&&report.openingCrates==10&&report.openingEmeralds==8&&'
ReplaceOnce 'report.openingFloor==97&&report.openingPowers==6&&report.openingVacant==2' 'report.openingFloor==68&&report.openingPowers==5&&report.openingVacant==2'
ReplaceOnce 'b.Goals["crate"]<39' 'b.Goals["crate"]<10'
ReplaceOnce 'b.Pieces.Values.Any(p=>p.family=="emerald"&&p.IsAnchor&&p.hp<8)' 'b.Goals["emerald"]<8'
ReplaceOnce 'b.Goals["floor"]<97' 'b.Goals["floor"]<68'
ReplaceOnce 'report.terminalMoves==3' 'report.terminalMoves==13'
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
ReplaceOnce '// PATH_FROM_NATIVE_REPORT' ($pathLines -join "`n            ")
$harness=Join-Path $review 'Level28DeviceHarness340.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level27DeviceHarness338.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e338027','9754a6ee1b8d4165b9cce1f22e340028')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e338027')){throw 'Level 27 harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e338027','9754a6ee1b8d4165b9cce1f22e340028').Replace('Level27DeviceHarness338','Level28DeviceHarness340')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration338') -or -not $build.Contains('HOTR_REVIEW338_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration338','integration340').Replace('HOTR_REVIEW338_','HOTR_REVIEW340_').Replace('0.9.167-level27-preview','0.9.168-level28-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration338')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration338','integration340').Replace('HOTR_REVIEW338_BUILD','HOTR_REVIEW340_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 28 Android preview'
