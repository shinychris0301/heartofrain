param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\HOTR_BuildTemp\Review268\Unity'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not [System.IO.Path]::GetFullPath($Root).StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase) -or
    [System.IO.Path]::GetFullPath($Clone) -ne 'E:\HOTR_BuildTemp\Review268\Unity') {
    throw 'Only the existing isolated E-drive Android preview clone is allowed.'
}
$target = Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264'
if (-not (Test-Path -LiteralPath (Join-Path $target 'CandidateDevice264.unity'))) {
    throw 'Expected isolated gameplay preview scene is missing.'
}
$sceneMeta = [System.IO.File]::ReadAllText((Join-Path $target 'CandidateDevice264.unity.meta'))
$sceneGuid = [regex]::Match($sceneMeta, '(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
if ($sceneGuid.Length -ne 32) { throw 'Preview scene GUID is invalid.' }
$settingsPath = Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset'
$settings = [System.IO.File]::ReadAllText($settingsPath)
if (-not $settings.Contains('  m_Scenes:')) { throw 'Editor build scenes are missing.' }
$settings = [regex]::Replace($settings,
    '(?m)^  - enabled: [01]\r?\n    path: Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264\.unity\r?\n    guid: [0-9a-f]{32}\r?\n?', '')
$settings = [regex]::Replace($settings, '(?m)^  - enabled: 1$', '  - enabled: 0')
$candidateScene = "  m_Scenes:`r`n  - enabled: 1`r`n    path: Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264.unity`r`n    guid: $sceneGuid"
$settings = $settings.Replace('  m_Scenes:', $candidateScene)
[System.IO.File]::WriteAllText($settingsPath, $settings, [System.Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $Root 'Verification\Tools\Review277\Level8AndroidHarness.cs.txt') `
    -Destination (Join-Path $target 'CandidateDeviceHarness264.cs') -Force
$builder = [System.IO.File]::ReadAllText((Join-Path $Root 'Verification\Tools\Review268\Level6PhoneBuild268.cs.txt'))
$builder = $builder.Replace('HOTR_REVIEW268_', 'HOTR_REVIEW277_')
$builder = $builder.Replace('com.heartoftherain.integration268', 'com.heartoftherain.integration277')
$builder = $builder.Replace('0.9.138-level6-candidate', '0.9.138-level8-preview')
$builder = $builder.Replace('Only the Level 6 test harness may compile', 'Only the Level 8 test harness may compile')
$builder = $builder.Replace('HOTR268 BUILD', 'HOTR277 BUILD')
[System.IO.File]::WriteAllText((Join-Path $target 'Editor\CandidatePhoneBuild264.cs'), $builder,
    [System.Text.UTF8Encoding]::new($false))
$adsGuardPath = Join-Path $Clone 'Assets\HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs'
$adsGuard = [System.IO.File]::ReadAllText($adsGuardPath)
$originalGuard = 'public sealed class AdvertisingBuildGuard107:IPreprocessBuildWithReport {public int callbackOrder=>-19000;public void OnPreprocessBuild(BuildReport report)=>AdvertisingBuild107.Guard(report);}'
$previewGuard = @'
public sealed class AdvertisingBuildGuard107:IPreprocessBuildWithReport {
    public int callbackOrder=>-19000;
    public void OnPreprocessBuild(BuildReport report){
#if HOTR_INTERNAL_LEVEL_PREVIEW264
        if(Environment.GetEnvironmentVariable("HOTR_REVIEW277_BUILD")=="1"&&
           PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)=="com.heartoftherain.integration277")return;
#endif
        AdvertisingBuild107.Guard(report);
    }
}
'@
if ($adsGuard.Contains($originalGuard)) {
    $adsGuard = $adsGuard.Replace($originalGuard, $previewGuard.TrimEnd())
    [System.IO.File]::WriteAllText($adsGuardPath, $adsGuard, [System.Text.UTF8Encoding]::new($false))
} elseif (-not $adsGuard.Contains($previewGuard.TrimEnd())) {
    throw 'Isolated ad policy insertion point changed.'
}
Write-Output 'Prepared active Level 8 gameplay harness in the isolated E: clone.'
