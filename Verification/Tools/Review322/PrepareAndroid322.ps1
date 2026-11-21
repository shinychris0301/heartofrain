$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$sourceClone = 'E:\HOTR_BuildTemp\Review321\Unity6'
$clone = 'E:\HOTR_BuildTemp\Review322\Unity6'
if (-not (Test-Path -LiteralPath (Join-Path $sourceClone 'ProjectSettings\ProjectVersion.txt'))) { throw 'Reviewed Android source clone missing' }
if (Test-Path -LiteralPath $clone) { throw 'Review322 clone already exists; inspect it instead of overwriting' }
Copy-Item -LiteralPath $sourceClone -Destination $clone -Recurse
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target = Join-Path $clone 'Assets\HeartOfTheRain'
$files = @(
    'M46\Runtime\BoardModel.cs', 'M46\Runtime\BoardPresentation.cs', 'M46\Runtime\M46AtlasBank.cs',
    'M47\Runtime\GameplayHUD.cs', 'M47\Runtime\GameplayScreen.cs',
    'M47\Runtime\ActiveBoardVisual281.cs', 'M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\AdvancedObstaclePresentationPure.cs', 'M48\Runtime\EffectResourcesPure.cs',
    'M48\Runtime\CampaignValidationPure.cs', 'M48\M48Chapter01Boards.asset'
)
foreach ($relative in $files) {
    $from = Join-Path $source $relative
    $to = Join-Path $target $relative
    Copy-Item -LiteralPath $from -Destination $to -Force
    if (Test-Path -LiteralPath ($from + '.meta')) { Copy-Item -LiteralPath ($from + '.meta') -Destination ($to + '.meta') -Force }
}
$art = Join-Path $source 'Gameplay\Art\Review322'
Copy-Item -LiteralPath $art -Destination (Join-Path $target 'Gameplay\Art') -Recurse -Force
Copy-Item -LiteralPath ($art + '.meta') -Destination (Join-Path $target 'Gameplay\Art\Review322.meta') -Force
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level16_Ghost322.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L016.json') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level16AndroidHarness.cs.txt') -Destination (Join-Path $target 'Verification\Review264\CandidateDeviceHarness264.cs') -Force
$utf8 = [System.Text.UTF8Encoding]::new($false)
$buildFile = Join-Path $target 'Verification\Review264\Editor\CandidatePhoneBuild264.cs'
$build = [System.IO.File]::ReadAllText($buildFile)
if (-not $build.Contains('com.heartoftherain.integration321')) { throw 'Unexpected build-template package' }
$build = $build.Replace('Review321','Review322').Replace('REVIEW321','REVIEW322').Replace('integration321','integration322').Replace('0.9.153-level15-preview','0.9.154-level16-preview')
[System.IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach ($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')) {
    $file = Join-Path $target $relative
    $content = [System.IO.File]::ReadAllText($file)
    if (-not $content.Contains('com.heartoftherain.integration321')) { throw "Unexpected build guard $relative" }
    $content = $content.Replace('HOTR_REVIEW321_BUILD','HOTR_REVIEW322_BUILD').Replace('integration321','integration322')
    [System.IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output "Prepared isolated Level 16 Android preview at $clone"
