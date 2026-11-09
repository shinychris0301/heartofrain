param(
    [Parameter(Mandatory=$true)][string]$BuildProject
)
$ErrorActionPreference = 'Stop'
$sourceRoot = Join-Path (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path 'Unity\Assets\HeartOfTheRain'
$buildRoot = Join-Path (Resolve-Path -LiteralPath $BuildProject).Path 'Assets\HeartOfTheRain'
$relativePaths = @(
    'App\Home\Runtime\HomeLayoutEngine.cs',
    'App\Home\Runtime\HomePage.cs',
    'App\PreLevel\PreLevelAssets.asset',
    'App\PreLevel\Runtime\HomeLevelFlow.cs',
    'App\Advertising\Runtime\InterstitialAds129.cs',
    'Boosters\Runtime\BoosterTimelinePure.cs',
    'M46\Runtime\BoardPresentation.cs',
    'M46\Runtime\GameplayVisualR1.cs',
    'M46\Runtime\M46AtlasBank.cs',
    'M47\Runtime\GameplayCommandPreparation.cs',
    'M48\Runtime\EffectResourcesPure.cs',
    'M48\M48Chapter01Boards.asset',
    'M48\M48GameplayUIAssets.asset'
)
foreach ($relative in $relativePaths) {
    $source = Join-Path $sourceRoot $relative
    $built = Join-Path $buildRoot $relative
    if (-not (Test-Path -LiteralPath $source) -or -not (Test-Path -LiteralPath $built)) {
        throw "Missing Android visual input: $relative"
    }
    if ((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash) {
        throw "Stale Android build copy: $relative"
    }
}
Write-Output "PASS: $($relativePaths.Count) gameplay/ad source inputs match the current project."
