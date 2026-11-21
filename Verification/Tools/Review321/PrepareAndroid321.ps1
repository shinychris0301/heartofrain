$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone = 'E:\HOTR_BuildTemp\Review321\Unity6'
if (-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))) {
    throw 'The isolated E: Unity 6 clone is missing'
}
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target = Join-Path $clone 'Assets\HeartOfTheRain'
$files = @(
    'M46\Runtime\BoardModel.cs',
    'M46\Runtime\BoardPresentation.cs',
    'M47\Runtime\SafeCounter280.cs',
    'M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\AdvancedObstaclePresentationPure.cs',
    'M48\Runtime\SafeCoinRules280.cs',
    'M48\M48Chapter01Boards.asset'
)
foreach ($rel in $files) {
    $from = Join-Path $source $rel
    $to = Join-Path $target $rel
    if (-not (Test-Path -LiteralPath $from)) { throw "Missing source $from" }
    Copy-Item -LiteralPath $from -Destination $to -Force
    if (Test-Path -LiteralPath ($from + '.meta')) {
        Copy-Item -LiteralPath ($from + '.meta') -Destination ($to + '.meta') -Force
    }
}
$artRel = 'Gameplay\Art\Review321'
Copy-Item -LiteralPath (Join-Path $source $artRel) -Destination (Join-Path $target 'Gameplay\Art') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $source ($artRel + '.meta')) -Destination (Join-Path $target 'Gameplay\Art\Review321.meta') -Force
Copy-Item -LiteralPath (Join-Path $root 'Verification\Campaign\Review321\C01_L015_Candidate.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L015.json') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level15AndroidHarness.cs.txt') -Destination (Join-Path $target 'Verification\Review264\CandidateDeviceHarness264.cs') -Force

$buildFile = Join-Path $target 'Verification\Review264\Editor\CandidatePhoneBuild264.cs'
$build = [System.IO.File]::ReadAllText($buildFile)
if (-not $build.Contains('com.heartoftherain.integration292')) { throw 'Unexpected isolated build template' }
$build = $build.Replace('Review292','Review321').Replace('REVIEW292','REVIEW321').Replace('integration292','integration321')
$build = $build.Replace('0.9.146-level14-preview','0.9.153-level15-preview')
[System.IO.File]::WriteAllText($buildFile,$build,[System.Text.UTF8Encoding]::new($false))
foreach ($rel in @(
    'App\Advertising\Editor\AdvertisingBuild107.cs',
    'App\ServerGameplay\Editor\StagingServerBuild104.cs',
    'App\ServerGameplay\Editor\SdkCheckoutBuild125.cs'
)) {
    $file = Join-Path $target $rel
    $content = [System.IO.File]::ReadAllText($file)
    if (-not $content.Contains('com.heartoftherain.integration292')) { throw "Unexpected build guard $rel" }
    $content = $content.Replace('HOTR_REVIEW292_BUILD','HOTR_REVIEW321_BUILD').Replace('integration292','integration321')
    [System.IO.File]::WriteAllText($file,$content,[System.Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 15 Android preview: $clone"
