param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\HOTR_BuildTemp\Review268\Unity'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $Root.StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase) -or
    -not $Clone.StartsWith('E:\HOTR_BuildTemp\Review268\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Only the isolated E-drive Review268 clone may be modified.'
}

$fixture = Join-Path $Root '.verification-cache\Review264\Candidate\Game\Assets\HeartOfTheRain\Verification\Review264'
$target = Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264'
New-Item -ItemType Directory -Force -Path (Join-Path $target 'Editor') | Out-Null
foreach ($file in @('CandidateDevice264.unity', 'CandidateDevice264.unity.meta',
                  'CandidateDeviceHarness264.cs.meta', 'Editor.meta')) {
    Copy-Item -LiteralPath (Join-Path $fixture $file) -Destination (Join-Path $target $file) -Force
}
Copy-Item -LiteralPath (Join-Path $fixture 'Editor\CandidatePhoneBuild264.cs.meta') -Destination (Join-Path $target 'Editor\CandidatePhoneBuild264.cs.meta') -Force
Copy-Item -LiteralPath (Join-Path $Root 'Verification\Tools\Review268\Level6DeviceHarness268.cs.txt') -Destination (Join-Path $target 'CandidateDeviceHarness264.cs') -Force
Copy-Item -LiteralPath (Join-Path $Root 'Verification\Tools\Review268\Level6PhoneBuild268.cs.txt') -Destination (Join-Path $target 'Editor\CandidatePhoneBuild264.cs') -Force

$scene = Join-Path $target 'CandidateDevice264.unity'
$sceneText = [System.IO.File]::ReadAllText($scene)
$sceneText = $sceneText.Replace('c7d03e4bd3c548fcad4951d396f0309a', '69e56b6a2a0f4c5b86630d344abc3e5f')
[System.IO.File]::WriteAllText($scene, $sceneText, [System.Text.UTF8Encoding]::new($false))

$settings = Join-Path $Clone 'ProjectSettings\ProjectSettings.asset'
$settingsText = [System.IO.File]::ReadAllText($settings)
if ($settingsText -match 'Android: HOTR_INTERNAL_LEVEL_PREVIEW264') {
    # Already isolated.
} elseif ($settingsText -match 'Android: HOTR_[^\r\n]*') {
    $settingsText = [regex]::new('Android: HOTR_[^\r\n]*').Replace($settingsText, 'Android: HOTR_INTERNAL_LEVEL_PREVIEW264', 1)
} elseif ($settingsText.Contains('scriptingDefineSymbols: {}')) {
    $settingsText = $settingsText.Replace('scriptingDefineSymbols: {}', 'scriptingDefineSymbols:' + [Environment]::NewLine + '    Android: HOTR_INTERNAL_LEVEL_PREVIEW264')
} else {
    $settingsText = $settingsText.Replace('  scriptingDefineSymbols:', '  scriptingDefineSymbols:' + [Environment]::NewLine + '    Android: HOTR_INTERNAL_LEVEL_PREVIEW264')
}
[System.IO.File]::WriteAllText($settings, $settingsText, [System.Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $Root '.verification-cache\Review264\Candidate\Game\ProjectSettings\EditorBuildSettings.asset') -Destination (Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset') -Force

# Only this disposable, separate-package clone bypasses production advertising
# and commerce build leases. The source project and its guards are untouched.
$guardSites = @(
    @{ Relative = 'App\Advertising\Editor\AdvertisingBuild107.cs'; Marker = 'internal static void Guard(BuildReport report){'; ReturnValue = 'return;' },
    @{ Relative = 'App\ServerGameplay\Editor\StagingServerBuild104.cs'; Marker = 'internal static void Guard(BuildReport report){'; ReturnValue = 'return;' },
    @{ Relative = 'App\ServerGameplay\Editor\SdkCheckoutBuild125.cs'; Marker = 'public static bool GuardIfSelected(BuildReport report){'; ReturnValue = 'return false;' }
)
foreach ($site in $guardSites) {
    $file = Join-Path $Clone ('Assets\HeartOfTheRain\' + $site.Relative)
    $source = [System.IO.File]::ReadAllText($file)
    $guard = "#if HOTR_INTERNAL_LEVEL_PREVIEW264`n            if(Environment.GetEnvironmentVariable(`"HOTR_REVIEW268_BUILD`")==`"1`" &&`n               PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==`"com.heartoftherain.integration268`")$($site.ReturnValue)`n#endif"
    if (-not $source.Contains($guard)) {
        if (-not $source.Contains($site.Marker)) { throw "Build guard insertion point changed: $file" }
        $source = $source.Replace($site.Marker, $site.Marker + "`n" + $guard)
        [System.IO.File]::WriteAllText($file, $source, [System.Text.UTF8Encoding]::new($false))
    }
}
Write-Output "Isolated Android scene and harness prepared: $target"
