param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\HOTR_BuildTemp\Review268\Unity'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ([IO.Path]::GetFullPath($Clone) -ne 'E:\HOTR_BuildTemp\Review268\Unity' -or
    -not [IO.Path]::GetFullPath($Root).StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use the existing E: preview clone and E: source only.'
}
$target = Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264'
$sources = @(
    @('FullFlowProbe279.cs.txt', (Join-Path $target 'FullFlowProbe279.cs')),
    @('FullFlowBuild279.cs.txt', (Join-Path $target 'Editor\FullFlowBuild279.cs'))
)
foreach ($pair in $sources) {
    $source = Join-Path $Root ('Verification\Tools\Review279\' + $pair[0])
    if (-not (Test-Path -LiteralPath $source) -or -not (Test-Path -LiteralPath (Split-Path $pair[1]))) {
        throw "Preview source or target is missing: $source"
    }
    Copy-Item -LiteralPath $source -Destination $pair[1] -Force
    if (-not (Test-Path -LiteralPath ($pair[1] + '.meta'))) {
        $meta = @"
fileFormatVersion: 2
guid: $([guid]::NewGuid().ToString('N'))
MonoImporter:
  externalObjects: {}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
  userData:
  assetBundleName:
  assetBundleVariant:
"@
        [IO.File]::WriteAllText($pair[1] + '.meta', $meta + [Environment]::NewLine,
            [Text.UTF8Encoding]::new($false))
    }
}
$settings = Join-Path $Root 'Unity\ProjectSettings\EditorBuildSettings.asset'
$value = [IO.File]::ReadAllText($settings)
if ($value -notmatch '(?s)- enabled: 1\s+path: Assets/HeartOfTheRain/App/Launch/Scenes/Launch.unity' -or
    $value -notmatch '(?s)- enabled: 1\s+path: Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity') {
    throw 'The production Launch and FirstStart scenes must be enabled in source.'
}
Copy-Item -LiteralPath $settings -Destination (Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset') -Force
$guardPath = Join-Path $Clone 'Assets\HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs'
$guard = [IO.File]::ReadAllText($guardPath)
if ($guard.Contains('HOTR_REVIEW278_BUILD')) {
    $guard = $guard.Replace('HOTR_REVIEW278_BUILD', 'HOTR_REVIEW279_BUILD')
    $guard = $guard.Replace('com.heartoftherain.integration278', 'com.heartoftherain.integration279')
    [IO.File]::WriteAllText($guardPath, $guard, [Text.UTF8Encoding]::new($false))
} elseif (-not $guard.Contains('HOTR_REVIEW279_BUILD')) {
    throw 'The isolated ad guard is missing.'
}
Write-Output 'Prepared the E: Level 9 Home-flow preview; production source is unchanged.'
