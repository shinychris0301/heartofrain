param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\HOTR_BuildTemp\Review268\Unity'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ([IO.Path]::GetFullPath($Clone) -ne 'E:\HOTR_BuildTemp\Review268\Unity' -or
    -not [IO.Path]::GetFullPath($Root).StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use only the existing E: preview clone and an E: source.'
}
$target = Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264'
if (-not (Test-Path -LiteralPath (Join-Path $target 'CandidateDevice264.unity'))) {
    throw 'The isolated gameplay scene is missing.'
}
$settings = [IO.File]::ReadAllText((Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset'))
if ($settings -notmatch '(?s)- enabled: 1\s+path: Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264.unity') {
    throw 'The isolated gameplay scene must be the enabled Android scene.'
}
Copy-Item -LiteralPath (Join-Path $Root 'Verification\Tools\Review277\Level9AndroidHarness.cs.txt') `
    -Destination (Join-Path $target 'CandidateDeviceHarness264.cs') -Force
$builder = [IO.File]::ReadAllText((Join-Path $Root 'Verification\Tools\Review268\Level6PhoneBuild268.cs.txt'))
$builder = $builder.Replace('HOTR_REVIEW268_', 'HOTR_REVIEW278_')
$builder = $builder.Replace('com.heartoftherain.integration268', 'com.heartoftherain.integration278')
$builder = $builder.Replace('0.9.138-level6-candidate', '0.9.138-level9-preview')
$builder = $builder.Replace('Only the Level 6 test harness may compile', 'Only the Level 9 test harness may compile')
$builder = $builder.Replace('HOTR268 BUILD', 'HOTR278 BUILD')
[IO.File]::WriteAllText((Join-Path $target 'Editor\CandidatePhoneBuild264.cs'), $builder,
    [Text.UTF8Encoding]::new($false))
$guardPath = Join-Path $Clone 'Assets\HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs'
$guard = [IO.File]::ReadAllText($guardPath)
if ($guard.Contains('HOTR_REVIEW277_BUILD')) {
    $guard = $guard.Replace('HOTR_REVIEW277_BUILD', 'HOTR_REVIEW278_BUILD')
    $guard = $guard.Replace('com.heartoftherain.integration277', 'com.heartoftherain.integration278')
    [IO.File]::WriteAllText($guardPath, $guard, [Text.UTF8Encoding]::new($false))
} elseif (-not $guard.Contains('HOTR_REVIEW278_BUILD')) {
    throw 'The E: preview guard is missing; the production guard is unchanged.'
}
Write-Output 'Prepared active Level 9 Android gameplay harness in the isolated E: clone.'
