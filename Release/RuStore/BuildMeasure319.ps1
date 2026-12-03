# Review 291 measurement build 6: v313 snapshot clone with the step 1-5 texture imports (Profile, gameplay, eight clarity artworks, 19 Home and PreLevel textures, three Profile banners) and the ProfileAssets fix. Not a release; do not upload.
param([switch]$Check,[switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = 'E:\HOTR_BuildTemp\Review291\Game'
$config = Join-Path $PSScriptRoot 'direct-live-319-measure.json'
$apk = Join-Path $PSScriptRoot 'Builds\HeartOfTheRain_Measure319.apk'
$evidence = Join-Path $repo 'Verification\Evidence\Review291\Build319'
$unity = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
$javaHome = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK'
$gradleHome = 'E:\HOTR_FontGradleCache'
$buildTemp = 'E:\HOTR_BuildTemp\Review291Temp'
$privateDirectory = Join-Path $env:LOCALAPPDATA 'HeartOfTheRain\ReleaseSigning\RuStore'
$keystore = Join-Path $privateDirectory 'heartoftherain-release.keystore'
$protectedPath = Join-Path $privateDirectory 'password.dpapi'
$expectedCert = '7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d'
foreach ($path in @($repo, $project, $config, $apk, $evidence, $unity, $javaHome, $gradleHome, $buildTemp)) {
    if (-not [System.IO.Path]::GetFullPath($path).StartsWith('E:\', [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Project or build path is not on E: $path"
    }
}
foreach ($path in @($project, $config, $unity, $javaHome, $keystore)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required build input missing: $path" }
}
$release = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json
if ($release.versionCode -ne 319 -or $release.packageName -ne 'com.heartoftherain.game' -or
    $release.environment -ne 'production' -or $release.signingCertificateSha256 -ne $expectedCert) {
    throw 'The versioned production release configuration is invalid.'
}
$settings = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings\ProjectSettings.asset') -Raw
if ($settings -notmatch '(?m)^  bundleVersion: 0\.9\.152$' -or
    $settings -notmatch '(?m)^  AndroidBundleVersionCode: 319$') {
    throw 'The isolated build snapshot is not the expected code-319 measurement source.'
}
$releaseBindings = @(
    'Assets\HeartOfTheRain\App\Home\HomePageAssets.asset',
    'Assets\HeartOfTheRain\App\Journey\JourneyAssets.asset',
    'Assets\HeartOfTheRain\App\Profile\Resources\HeartOfTheRainProfile\Config.asset',
    'Assets\HeartOfTheRain\Resources\HOTR_TeamsAccess109\Assets.asset'
)
foreach ($binding in $releaseBindings) {
    $content = Get-Content -LiteralPath (Join-Path $project $binding) -Raw
    if ($content -match '98115a2e1cf44b93a5bc9e0f8b827367|c72a4dd8e5b54a59a43656c1ff853e8e|cd3125ceec714c27bc259a2facf96bf9') {
        throw "Unreviewed portrait redesign binding is present in release snapshot: $binding"
    }
}
$journeyAsset = Get-Content -LiteralPath (Join-Path $project 'Assets\HeartOfTheRain\App\Journey\JourneyAssets.asset') -Raw
$sharedBackground = Get-Content -LiteralPath (Join-Path $project 'Assets\HeartOfTheRain\Resources\HOTR_TeamsAccess109\Assets.asset') -Raw
$approvedBackdrop = '(?m)^  - id: TA_Background\r?\n    sprite: \{fileID: 21300000, guid: aad9493a907f5cf5aba91e7fb5831d55, type: 3\}'
if ($journeyAsset -notmatch $approvedBackdrop -or $sharedBackground -notmatch $approvedBackdrop) {
    throw 'Journey and Teams must bind the same approved background sprite.'
}
if ($Check) {
    Write-Output 'CHECK PASS: code-319 measurement clone, shared Journey background, metadata, Unity editor, and release keystore are present.'
    Write-Output "Project, APK, logs, Gradle cache and temporary build paths are on E: ($buildTemp)."
    Write-Output ('Original protected signing input present: ' + (Test-Path -LiteralPath $protectedPath))
    exit 0
}
if (-not $VerifyOnly) {
    if (Test-Path -LiteralPath $apk) { throw 'The measurement APK already exists; refusing to overwrite it.' }
    if (-not (Test-Path -LiteralPath $protectedPath) -or
        -not [Environment]::GetEnvironmentVariable('HOTR_RELEASE_SIGNING_PASSWORD')) {
        throw 'Original signing input unavailable. Launch through BuildMeasure319.py.'
    }
    New-Item -ItemType Directory -Path $evidence -Force | Out-Null
    New-Item -ItemType Directory -Path $buildTemp -Force | Out-Null
    $oldTemp = $env:TEMP
    $oldTmp = $env:TMP
    $oldTmpDir = $env:TMPDIR
    try {
        $env:HOTR_RELEASE_KEYSTORE = $keystore
        $env:HOTR_RUSTORE_RELEASE_CONFIG = $config
        $env:HOTR_DIRECT137_VERSION = '0.9.152'
        $env:HOTR_DIRECT137_APK = $apk
        $env:HOTR_DIRECT137_OUT = $evidence
        $env:HOTR_BUILD_CHANNEL = 'direct_live'
        $env:GRADLE_USER_HOME = $gradleHome
        $env:JAVA_HOME = $javaHome
        $env:TEMP = $buildTemp
        $env:TMP = $buildTemp
        $env:TMPDIR = $buildTemp
        $log = Join-Path $evidence 'Unity6Measure319.log'
        $arguments = '-batchmode -nographics -projectPath "' + $project + '" -buildTarget Android -executeMethod HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run -logFile "' + $log + '"'
        $unityProcess = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
        if ($unityProcess.ExitCode -ne 0) { throw "Unity build failed with exit code $($unityProcess.ExitCode)." }
    } finally {
        $env:TEMP = $oldTemp
        $env:TMP = $oldTmp
        if ($null -eq $oldTmpDir) { Remove-Item Env:TMPDIR -ErrorAction SilentlyContinue } else { $env:TMPDIR = $oldTmpDir }
        foreach ($name in @('HOTR_RELEASE_SIGNING_PASSWORD','HOTR_RELEASE_KEYSTORE','HOTR_RUSTORE_RELEASE_CONFIG',
            'HOTR_DIRECT137_VERSION','HOTR_DIRECT137_APK','HOTR_DIRECT137_OUT','HOTR_BUILD_CHANNEL')) {
            Remove-Item "Env:$name" -ErrorAction SilentlyContinue
        }
    }
}
$receipt = Get-Content -LiteralPath (Join-Path $evidence 'Native.json') -Raw | ConvertFrom-Json
if ($receipt.status -ne 'PASS_DIRECT_LIVE293' -or $receipt.versionCode -ne 319 -or
    $receipt.version -ne '0.9.152' -or $receipt.errors -ne 0 -or $receipt.warnings -ne 0 -or
    $receipt.sandbox -or -not $receipt.customSigning -or -not (Test-Path -LiteralPath $apk)) {
    throw 'The Unity release receipt does not describe a clean signed code-319 measurement build.'
}
$actualHash = (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualHash -ne $receipt.apkSha256) { throw 'The APK SHA-256 differs from the Unity receipt.' }
$sdk = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK'
$aapt = Join-Path $sdk 'build-tools\36.0.0\aapt.exe'
$apksigner = Join-Path $sdk 'build-tools\36.0.0\apksigner.bat'
$env:JAVA_HOME = $javaHome
$badging = & $aapt dump badging $apk | Select-Object -First 1
if ($badging -notmatch "name='com\.heartoftherain\.game' versionCode='319' versionName='0\.9\.152'") {
    throw "APK package/version metadata mismatch: $badging"
}
$signature = & $apksigner verify --print-certs $apk
if ($LASTEXITCODE -ne 0 -or ($signature -join "`n") -notmatch $expectedCert) {
    throw 'APK signature verification failed or uses an unexpected release certificate.'
}
Write-Output "BUILD PASS: $apk"
Write-Output "Version: 0.9.152 (319) MEASUREMENT BUILD, do not upload; SHA-256: $actualHash"
Write-Output "Release certificate SHA-256: $expectedCert"
