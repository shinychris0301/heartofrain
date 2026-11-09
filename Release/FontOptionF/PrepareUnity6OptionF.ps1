param(
    [Parameter(Mandatory = $true)][string]$ProjectPath,
    [Parameter(Mandatory = $true)][string]$UnityEditorPath,
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath($ProjectPath).TrimEnd('\')
$source = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\Unity')).TrimEnd('\')
if ($project.Equals($source, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Prepare Option F only in an isolated Unity 6 copy; the source project targets Unity 2022.'
}
if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets')) -or
    -not (Test-Path -LiteralPath $UnityEditorPath)) { throw 'Project or Unity Editor path is missing.' }
$package = Get-ChildItem -LiteralPath (Join-Path $project 'Library\PackageCache') -Directory -Filter 'com.unity.ugui@*' |
    ForEach-Object { Join-Path $_.FullName 'Package Resources\TMP Essential Resources.unitypackage' } |
    Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $package) { throw 'The Unity 6 uGUI TMP Essential Resources package is missing.' }
$fontRoot = Join-Path $project 'Assets\HeartOfTheRain\Branding\Fonts\OptionF'
$targetAssets = Join-Path $project 'Assets'
$shader = Join-Path $project 'Assets\TextMesh Pro\Shaders\TMP_SDF-Mobile.shader'

function Assert-Prepared {
    if (-not (Test-Path -LiteralPath $shader) -or
        -not (Select-String -LiteralPath $shader -SimpleMatch 'step(input.texcoord0.w, 0)' -Quiet)) {
        throw 'The Unity 6 TMP mobile shader is not installed.'
    }
    $rolesPath = Join-Path $fontRoot 'OptionFFontRoles.asset'
    $roles = Get-Content -LiteralPath $rolesPath -Raw
    foreach ($name in @('Rubik_800_U6','Rubik_700_U6','Onest_700_U6','Onest_500_U6')) {
        $asset = Join-Path $fontRoot ($name + '_SDF.asset')
        $meta = Get-Content -LiteralPath ($asset + '.meta') -Raw
        $guid = [regex]::Match($meta, '(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
        $body = Get-Content -LiteralPath $asset -Raw
        if (-not $guid -or -not $roles.Contains($guid) -or
            -not $body.Contains('m_AtlasPopulationMode: 0') -or
            -not $body.Contains('m_CharacterTable:')) {
            throw "Unity 6 font asset is not baked and bound: $name"
        }
    }
    $startMaterial = Join-Path $fontRoot 'StartLevel_Rubik800.mat'
    $startMeta = Join-Path $fontRoot 'StartLevel_Rubik800.mat.meta'
    $rubikMeta = Join-Path $fontRoot 'Rubik_800_U6_SDF.asset.meta'
    $homeAsset = Join-Path $targetAssets 'HeartOfTheRain\App\Home\HomePageAssets.asset'
    $materialGuid = [regex]::Match((Get-Content -LiteralPath $startMeta -Raw), '(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
    $rubikGuid = [regex]::Match((Get-Content -LiteralPath $rubikMeta -Raw), '(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
    if (-not $materialGuid -or -not $rubikGuid -or
        -not (Select-String -LiteralPath $startMaterial -SimpleMatch "guid: $rubikGuid" -Quiet) -or
        -not (Select-String -LiteralPath $homeAsset -SimpleMatch "guid: $materialGuid" -Quiet)) {
        throw 'Start Level material is not bound to the Unity 6 Rubik atlas and Home asset.'
    }
    $teamsMaterial = Join-Path $fontRoot 'PageHeader_Rubik800.mat'
    $teamsMeta = Join-Path $fontRoot 'PageHeader_Rubik800.mat.meta'
    $teamsGuid = [regex]::Match((Get-Content -LiteralPath $teamsMeta -Raw), '(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
    if (-not $teamsGuid -or -not $roles.Contains($teamsGuid) -or
        -not (Select-String -LiteralPath $teamsMaterial -SimpleMatch "guid: $rubikGuid" -Quiet) -or
        -not (Select-String -LiteralPath $teamsMaterial -SimpleMatch 'OUTLINE_ON' -Quiet) -or
        -not (Select-String -LiteralPath $teamsMaterial -SimpleMatch 'UNDERLAY_ON' -Quiet)) {
        throw 'Page title material is not bound to the Unity 6 Rubik atlas and font roles.'
    }
    Write-Output 'OPTION_F_UNITY6_PREPARED: matching TMP shader and four baked font assets.'
}

if ($Check) { Assert-Prepared; return }

$sourceAssets = Join-Path $source 'Assets'
$sourceFonts = Join-Path $sourceAssets 'HeartOfTheRain\Branding\Fonts\OptionF'
$targetFonts = Join-Path $targetAssets 'HeartOfTheRain\Branding\Fonts\OptionF'
New-Item -ItemType Directory -Path $targetFonts -Force | Out-Null
Get-ChildItem -LiteralPath $sourceFonts -Force | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $targetFonts -Recurse -Force
}
foreach ($rel in @(
    'HeartOfTheRain\App\Home\HomePageAssets.asset',
    'HeartOfTheRain\App\Home\Runtime\HomePageAssets.cs',
    'HeartOfTheRain\App\Home\Runtime\HomePage.cs',
    'HeartOfTheRain\App\Home\Runtime\HomeLayoutEngine.cs',
    'HeartOfTheRain\App\Shop\Runtime\ShopPage.cs',
    'HeartOfTheRain\App\PreLevel\Runtime\PreLevelModal.cs',
    'HeartOfTheRain\App\OnlineSocial\Runtime\OnlinePlayersPage82.cs',
    'HeartOfTheRain\App\OnlineSocial\Runtime\LeaderboardR3Layout118.cs',
    'HeartOfTheRain\App\OnlineSocial\Runtime\OnlineSocialSurface82.cs',
    'HeartOfTheRain\App\OnlineSocial\Runtime\OnlineTeamsPage82.cs',
    'HeartOfTheRain\App\TeamsAccess\Runtime\TeamsAccessLayout109.cs',
    'HeartOfTheRain\App\Profile\Runtime\DailyGiftPage.cs',
    'HeartOfTheRain\App\Profile\Runtime\WellworksPage.cs',
    'HeartOfTheRain\App\Profile\Runtime\RainCupPage.cs',
    'HeartOfTheRain\App\Profile\Runtime\ProfilePage.cs',
    'HeartOfTheRain\App\AppSettings\Runtime\AppSettingsPage.cs',
    'HeartOfTheRain\App\AppSettings\Runtime\AppSettingsLayout.cs',
    'HeartOfTheRain\App\AccountDesign\AccountModal.cs',
    'HeartOfTheRain\App\Journey\Runtime\JourneyPage.cs',
    'HeartOfTheRain\App\Journey\Runtime\JourneyLayout.cs',
    'HeartOfTheRain\App\Journey\JourneyAssets.asset',
    'HeartOfTheRain\App\Shop\Runtime\ShopLayout.cs',
    'HeartOfTheRain\App\FirstStart\Runtime\FirstStartPage.cs',
    'HeartOfTheRain\App\NoMovesDesign\NoMovesAssets.cs',
    'HeartOfTheRain\App\NoMovesDesign\NoMovesPage.cs',
    'HeartOfTheRain\App\NoMovesDesign\NoMovesR3Binding.cs',
    'HeartOfTheRain\App\NoMovesDesign\Runtime\NoMovesOverlayView.cs',
    'HeartOfTheRain\App\Celebrations\Runtime\ChapterCelebrationPlayer.cs',
    'HeartOfTheRain\App\GameplayLoadingDesign\GameplayLoadingPage.cs',
    'HeartOfTheRain\App\PreLevel\Runtime\HomeLevelFlow.cs',
    'HeartOfTheRain\Resources\HOTR_NoMoves\Design.asset',
    'HeartOfTheRain\M47\Runtime\GameplayHUD.cs',
    'HeartOfTheRain\M47\Runtime\GameplayUIAssets.cs',
    'HeartOfTheRain\M47\GameplayUIAssets.asset',
    'HeartOfTheRain\M48\M48GameplayUIAssets.asset',
    'HeartOfTheRain\App\RainCupDesign\RainCupDesignLayout.cs',
    'HeartOfTheRain\App\WellworksDesign\WellworksDesignLayout.cs'
)) { Copy-Item -LiteralPath (Join-Path $sourceAssets $rel) -Destination (Join-Path $targetAssets $rel) -Force }

$stage = Join-Path $project 'Library\HOTR_OptionF_TMP6_Package'
New-Item -ItemType Directory -Path $stage -Force | Out-Null
& tar.exe -xzf $package -C $stage
if ($LASTEXITCODE -ne 0) { throw 'Could not extract the official Unity 6 TMP resources.' }
foreach ($entry in Get-ChildItem -LiteralPath $stage -Directory) {
    $rel = (Get-Content -LiteralPath (Join-Path $entry.FullName 'pathname') -Raw).Trim().Replace('/', '\')
    if (-not ($rel -eq 'Assets\TextMesh Pro' -or
        $rel.StartsWith('Assets\TextMesh Pro\', [StringComparison]::OrdinalIgnoreCase))) {
        throw "Unexpected package path: $rel"
    }
    $dest = [IO.Path]::GetFullPath((Join-Path $project $rel))
    if (-not $dest.StartsWith($project + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw 'TMP resource path escaped the isolated project.'
    }
    $asset = Join-Path $entry.FullName 'asset'
    if (Test-Path -LiteralPath $asset) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
        Copy-Item -LiteralPath $asset -Destination $dest -Force
    } else { New-Item -ItemType Directory -Path $dest -Force | Out-Null }
    $meta = Join-Path $entry.FullName 'asset.meta'
    if (Test-Path -LiteralPath $meta) { Copy-Item -LiteralPath $meta -Destination ($dest + '.meta') -Force }
}

$log = Join-Path $project 'Library\OptionF_Unity6_Prepare.log'
$arguments = @('-batchmode','-nographics','-quit','-projectPath',"`"$project`"",'-buildTarget','Android',
    '-executeMethod','HeartOfTheRain.Branding.Fonts.Editor.OptionFFontSetup.BuildUnity6Variant','-logFile',"`"$log`"")
Start-Process -FilePath $UnityEditorPath -ArgumentList $arguments -WindowStyle Hidden -Wait | Out-Null
if (-not (Test-Path -LiteralPath $log) -or
    -not (Select-String -LiteralPath $log -SimpleMatch 'Option F Unity 6 TMP variant ready.' -Quiet) -or
    -not (Select-String -LiteralPath $log -SimpleMatch 'Exiting batchmode successfully now!' -Quiet)) {
    throw "Unity 6 atlas generation did not complete; inspect $log"
}
Assert-Prepared
