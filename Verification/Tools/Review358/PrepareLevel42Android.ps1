$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone = 'E:\HOTR_BuildTemp\Review331\Unity6'
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target = Join-Path $clone 'Assets\HeartOfTheRain'
$report = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review358\Level42Preflight.json') -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL42_PREFLIGHT' -or @($report.path).Count -lt 1 -or
    $report.bestEggs -ne 0 -or $report.bestCrates -ne 0 -or $report.bestVacant -ne 0) {
    throw 'Level 42 candidate route has not passed'
}
if (-not (Test-Path -LiteralPath $target)) { throw 'E: isolated Unity clone missing' }
foreach ($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')) {
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level42_EggCrate358.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L042.json') -Force
$review = Join-Path $target 'Verification\Review264'
$template = [IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review358\Level42DeviceHarness358.cs.txt'))
$pathLines = @($report.path | ForEach-Object {
    if ($_.kind -notin @('swap','tap')) { throw "Unsupported action $($_.kind)" }
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
if (-not $template.Contains('// PATH_FROM_MODEL_REPORT')) { throw 'Harness path marker missing' }
$template = $template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness = Join-Path $review 'Level42DeviceHarness358.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$oldGuid = '9754a6ee1b8d4165b9cce1f22e356041'
$newGuid = '9754a6ee1b8d4165b9cce1f22e358042'
$meta = [IO.File]::ReadAllText((Join-Path $review 'Level41DeviceHarness356.cs.meta'))
if (-not $meta.Contains($oldGuid)) { throw 'Level 41 harness meta differs' }
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene = Join-Path $review 'CandidateDevice264.unity'
$sceneText = [IO.File]::ReadAllText($scene)
if (-not $sceneText.Contains($oldGuid)) { throw 'Level 41 scene binding missing' }
$sceneText = $sceneText.Replace($oldGuid,$newGuid).Replace('Level41DeviceHarness356','Level42DeviceHarness358')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile = Join-Path $review 'Editor\CandidatePhoneBuild264.cs'
$build = [IO.File]::ReadAllText($buildFile)
if (-not $build.Contains('integration356') -or -not $build.Contains('HOTR_REVIEW356_APK')) { throw 'Unexpected isolated build template' }
$build = $build.Replace('integration356','integration358').Replace('HOTR_REVIEW356_','HOTR_REVIEW358_').Replace('0.9.182-level41-preview','0.9.183-level42-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach ($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')) {
    $file = Join-Path $target $relative
    $content = [IO.File]::ReadAllText($file)
    if (-not $content.Contains('integration356')) { throw "Unexpected build guard $relative" }
    $content = $content.Replace('integration356','integration358').Replace('HOTR_REVIEW356_BUILD','HOTR_REVIEW358_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared E: isolated Level 42 Android preview: $($report.bestActions) checked actions"
