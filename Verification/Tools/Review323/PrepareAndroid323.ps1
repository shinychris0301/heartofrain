$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$sourceClone = 'E:\HOTR_BuildTemp\Review322\Unity6'
$clone = 'E:\HOTR_BuildTemp\Review323\Unity6'
if (-not (Test-Path -LiteralPath (Join-Path $sourceClone 'ProjectSettings\ProjectVersion.txt'))) { throw 'Reviewed Android source clone missing' }
if (Test-Path -LiteralPath $clone) { throw 'Review323 clone already exists; inspect it instead of overwriting' }
Copy-Item -LiteralPath $sourceClone -Destination $clone -Recurse
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target = Join-Path $clone 'Assets\HeartOfTheRain'
$files = @(
    'M46\Runtime\BoardModel.cs', 'M46\Runtime\BoardContinuation.cs', 'M46\Runtime\BoardPresentation.cs',
    'M46\Runtime\M46AtlasBank.cs', 'Boosters\Runtime\BoosterRulesPure.cs',
    'M47\Runtime\GameplayHUD.cs', 'M47\Runtime\GameplayScreen.cs',
    'M48\Runtime\CampaignValidationPure.cs', 'M48\M48Chapter01Boards.asset'
)
foreach ($relative in $files) {
    $from = Join-Path $source $relative
    $to = Join-Path $target $relative
    Copy-Item -LiteralPath $from -Destination $to -Force
    if (Test-Path -LiteralPath ($from + '.meta')) { Copy-Item -LiteralPath ($from + '.meta') -Destination ($to + '.meta') -Force }
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level17_GhostRam323.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L017.json') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level17AndroidHarness.cs.txt') -Destination (Join-Path $target 'Verification\Review264\CandidateDeviceHarness264.cs') -Force
$utf8 = [System.Text.UTF8Encoding]::new($false)
$buildFile = Join-Path $target 'Verification\Review264\Editor\CandidatePhoneBuild264.cs'
$build = [System.IO.File]::ReadAllText($buildFile)
if (-not $build.Contains('com.heartoftherain.integration322')) { throw 'Unexpected build-template package' }
$build = $build.Replace('Review322','Review323').Replace('REVIEW322','REVIEW323').Replace('integration322','integration323').Replace('0.9.154-level16-preview','0.9.155-level17-preview')
[System.IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach ($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')) {
    $file = Join-Path $target $relative
    $content = [System.IO.File]::ReadAllText($file)
    if (-not $content.Contains('com.heartoftherain.integration322')) { throw "Unexpected build guard $relative" }
    $content = $content.Replace('HOTR_REVIEW322_BUILD','HOTR_REVIEW323_BUILD').Replace('integration322','integration323')
    [System.IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output "Prepared isolated Level 17 Android preview at $clone"
