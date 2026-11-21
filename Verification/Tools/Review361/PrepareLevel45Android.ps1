$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone = 'E:\HOTR_BuildTemp\Review331\Unity6'
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target = Join-Path $clone 'Assets\HeartOfTheRain'
$report = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review361\Level45Preflight.json') -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL45_PREFLIGHT' -or $report.bestEggs -ne 0 -or
    $report.bestLasers -ne 0 -or $report.bestFloor -ne 0 -or $report.bestVacant -ne 0) {
    throw 'Level 45 model route must pass first'
}
if (-not (Test-Path -LiteralPath $target)) { throw 'Isolated E: Unity clone missing' }
foreach ($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')) {
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level45_EggLaserFloor361.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L045.json') -Force
$review = Join-Path $target 'Verification\Review264'
$template = [IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review360\Level44DeviceHarness360.cs.txt'))
$moves = @($report.path | ForEach-Object {
    if ($_.kind -notin @('swap','tap')) { throw "Unsupported move $($_.kind)" }
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
if (-not $template.Contains('// PATH_FROM_MODEL_REPORT')) { throw 'Harness marker missing' }
$template = $template.Replace('// PATH_FROM_MODEL_REPORT',($moves -join "`n            "))
$template = $template.Replace('Level44DeviceHarness360','Level45DeviceHarness361').Replace('Level 44','Level 45').Replace('Review360','Review361').Replace('HOTR360','HOTR361')
$template = $template.Replace('levels[43]','levels[44]').Replace('globalLevel==44','globalLevel==45').Replace('initialLevel=44','initialLevel=45')
$template = $template.Replace('level.rows==10&&level.activeCells.Length==80','level.rows==11&&level.activeCells.Length==85')
$template = $template.Replace('level.initialTiles.Length==2&&level.initialPowerUps.Length==6&&level.movesProposal==19','level.initialTiles.Length==13&&level.initialPowerUps.Length==5&&level.movesProposal==20')
$template = $template.Replace('level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==48&&','level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&')
$template = $template.Replace('level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6','level.obstacles.Count(o=>o.family=="laser"&&o.hp==3)==2')
$template = $template.Replace('bulbs','lasers').Replace('Bulbs','Lasers').Replace('rainlight','laser')
$template = $template.Replace('p.family=="cabinet"','p.family=="laser"')
$template = $template.Replace('report.openingMoves==19&&report.openingEggs==48&&report.openingLasers==24&&report.openingBodies==72','report.openingMoves==20&&report.openingEggs==63&&report.openingLasers==2&&report.openingBodies==67')
$template = $template.Replace('terminalMoves==19-CheckedPath.Length','terminalMoves==20-CheckedPath.Length')
$template = $template.Replace('PASS_LEVEL44_ANDROID','PASS_LEVEL45_ANDROID').Replace('FAIL_LEVEL44_ANDROID','FAIL_LEVEL45_ANDROID')
$template = $template.Replace('Egg HUD sprite is unbound','Egg HUD sprite is unbound')
$harness = Join-Path $review 'Level45DeviceHarness361.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$oldGuid = '9754a6ee1b8d4165b9cce1f22e360044'
$newGuid = '9754a6ee1b8d4165b9cce1f22e361045'
$meta = [IO.File]::ReadAllText((Join-Path $review 'Level44DeviceHarness360.cs.meta'))
if (-not $meta.Contains($oldGuid)) { throw 'Previous harness GUID differs' }
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene = Join-Path $review 'CandidateDevice264.unity'
$sceneText = [IO.File]::ReadAllText($scene)
if (-not $sceneText.Contains($oldGuid)) { throw 'Previous scene binding missing' }
$sceneText = $sceneText.Replace($oldGuid,$newGuid).Replace('Level44DeviceHarness360','Level45DeviceHarness361')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile = Join-Path $review 'Editor\CandidatePhoneBuild264.cs'
$build = [IO.File]::ReadAllText($buildFile)
if (-not $build.Contains('integration360') -or -not $build.Contains('HOTR_REVIEW360_APK')) { throw 'Unexpected isolated build template' }
$build = $build.Replace('integration360','integration361').Replace('HOTR_REVIEW360_','HOTR_REVIEW361_').Replace('0.9.185-level44-preview','0.9.186-level45-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach ($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')) {
    $file = Join-Path $target $relative
    $content = [IO.File]::ReadAllText($file)
    if (-not $content.Contains('integration360')) { throw "Unexpected build guard $relative" }
    $content = $content.Replace('integration360','integration361').Replace('HOTR_REVIEW360_BUILD','HOTR_REVIEW361_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared Level 45 isolated Android preview with $(@($report.path).Count) checked actions"
