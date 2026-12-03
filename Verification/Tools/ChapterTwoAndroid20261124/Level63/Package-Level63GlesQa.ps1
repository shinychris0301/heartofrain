param([switch]$PackagingAuthorized)
$ErrorActionPreference = 'Stop'
if (-not $PackagingAuthorized) { throw 'Explicit authorization is required to use the closed Level 63 generated build cache.' }
if (@(Get-Process Unity -ErrorAction SilentlyContinue).Count) { throw 'The Editor lease must be idle.' }

$root = 'E:/Projects/Heart_of_the_Rain'
$work = 'E:/HOTR_BuildTemp/ChapterTwo20261123'
$review = "$root/Verification/Campaign/Chapter2Draft/Level063DeviceReview/Android"
$base = "$review/Build063A"
$output = "$review/Build063B"
$generated = "$work/Build063A/GeneratedGradle"
$apk = "$work/GoldenHeart_Level063_Build063B.apk"
$preparedApk = "$generated/launcher/build/outputs/apk/debug/launcher-debug.apk"
$freeze = "$PSScriptRoot/Freeze-Level63GeneratedProject.py"
$engine = 'E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer'
$utf8 = [Text.UTF8Encoding]::new($false)

function Read-Json($path) { Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json }
function Write-Json($path, $record) { [IO.File]::WriteAllText($path, ($record | ConvertTo-Json -Depth 8), $utf8) }
function Sha($path) { (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() }

if ((Test-Path -LiteralPath $output) -or (Test-Path -LiteralPath $apk) -or (Test-Path -LiteralPath $preparedApk)) { throw 'Fresh B evidence and APK output are required.' }
if ((Get-PSDrive E).Free -lt 760000000) { throw 'The incremental package needs room for the signed APK and staging.' }
$aIdentity = Read-Json "$base/ApkIdentity.json"
$aDevice = Read-Json "$base/Device/Assessment.json"
$source = Read-Json "$base/ProductionSourceManifest.json"
$aGenerated = Read-Json "$base/GeneratedGradleInputs.json"
if ($aIdentity.versionCode -ne 31 -or -not $aIdentity.signatureV2 -or $aIdentity.scriptingBackend -ne 'Mono' -or
    (Sha $aIdentity.apk) -ne $aIdentity.sha256 -or $aDevice.status -ne 'PASS_LEVEL63_ANDROID_OS_ROUTE_AND_FINAL_OPENING' -or
    $aDevice.installed.graphicsLaunchOverride -ne '-force-gles' -or $aDevice.installed.installedSHA256 -ne $aIdentity.sha256 -or
    (Sha "$base/ProductionSourceManifest.json") -ne $aIdentity.sourceManifestSHA256 -or
    (Sha "$review/../SourceManifest.json") -ne $aIdentity.sourceManifestSHA256) { throw 'Exact qualified A and its applied OpenGL ES device replay are required.' }
foreach ($file in $source.files) { if ((Sha "$root/$($file.path)") -ne $file.sha256) { throw "Canonical input changed $($file.path)" } }

$env:TEMP = "$work/Build063B/Scratch/Gradle"
New-Item -ItemType Directory -Force -Path $env:TEMP, $output, "$output/AOriginalFiles", "$output/BGeneratedFiles" | Out-Null
$env:TMP = $env:TEMP
$env:PYTHONPYCACHEPREFIX = "$work/PythonCache"
$env:JAVA_HOME = "$engine/OpenJDK"
$env:GRADLE_USER_HOME = 'E:/HOTR_FontGradleCache'
$env:ANDROID_HOME = "$engine/SDK"
$env:ANDROID_USER_HOME = "$work/AndroidUser"
$env:JAVA_TOOL_OPTIONS = "-Djava.io.tmpdir=$env:TEMP -Duser.home=$env:ANDROID_USER_HOME"

Copy-Item -LiteralPath "$base/ProductionSourceManifest.json", "$base/ProbePreflight.json" -Destination $output
Copy-Item -LiteralPath "$base/FrozenNativeInputs" -Destination "$output/FrozenNativeInputs" -Recurse
Copy-Item -LiteralPath $PSCommandPath -Destination "$output/AsRun_Package-Level63GlesQa.ps1"
& python3.14 $freeze verify $generated "$base/GeneratedGradleInputs.json"
if ($LASTEXITCODE -ne 0) { throw 'The original generated A inputs are no longer exact.' }

$launcher = 'launcher/build.gradle'
$activity = 'unityLibrary/src/main/java/com/unity3d/player/UnityPlayerActivity.java'
$metadata = 'launcher/build/outputs/apk/debug/output-metadata.json'
$mergedReport = 'launcher/build/outputs/logs/manifest-merger-debug-report.txt'
$seen = @{}
foreach ($relative in @($launcher, $activity, $metadata, $mergedReport)) {
    $path = Join-Path $generated $relative
    $file = Get-Item -LiteralPath $path
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected linked input $relative" }
    $backup = Join-Path "$output/AOriginalFiles" $relative
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $backup) | Out-Null
    Copy-Item -LiteralPath $path -Destination $backup
    $seen[$relative] = [pscustomobject]@{ path = $path; backup = $backup; sha256 = (Sha $path); created = $file.CreationTimeUtc; written = $file.LastWriteTimeUtc }
}

$renderLine = '        return cmdLine;'
$renderOverride = '        return (cmdLine == null || cmdLine.isEmpty()) ? "-force-gles" : cmdLine + " -force-gles";'
$aLauncher = [IO.File]::ReadAllText($seen[$launcher].path)
$aActivity = [IO.File]::ReadAllText($seen[$activity].path)
if ([regex]::Matches($aLauncher, 'versionCode 31').Count -ne 1 -or
    [regex]::Matches($aLauncher, '0\.9\.176-level63a-mono-qa').Count -ne 1 -or
    [regex]::Matches($aActivity, [regex]::Escape($renderLine)).Count -ne 1) { throw 'Expected exact version and default-activity anchors.' }

$frozen = "$output/GeneratedGradleInputs.json"
$start = [DateTime]::UtcNow
$aRestore = Read-Json "$base/Restoration.json"
$delta = @()
try {
    [IO.File]::WriteAllText($seen[$launcher].path, $aLauncher.Replace('versionCode 31', 'versionCode 32').Replace('0.9.176-level63a-mono-qa', '0.9.176-level63b-mono-qa'), $utf8)
    [IO.File]::WriteAllText($seen[$activity].path, $aActivity.Replace($renderLine, $renderOverride), $utf8)
    foreach ($relative in @($launcher, $activity)) {
        $savedB = Join-Path "$output/BGeneratedFiles" $relative
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $savedB) | Out-Null
        Copy-Item -LiteralPath $seen[$relative].path -Destination $savedB
        $delta += [pscustomobject]@{ path = $relative; aSHA256 = $seen[$relative].sha256; bSHA256 = (Sha $savedB) }
    }
    & python3.14 $freeze capture $generated $frozen
    if ($LASTEXITCODE -ne 0) { throw 'B generated inputs did not freeze.' }
    $bGenerated = Read-Json $frozen
    $aHashes = @{}
    foreach ($file in $aGenerated.files) { $aHashes[$file.path] = $file.sha256 }
    $changes = @($bGenerated.files | Where-Object { $aHashes[$_.path] -ne $_.sha256 })
    if ($aGenerated.files.Count -ne $bGenerated.files.Count -or $changes.Count -ne 2 -or
        @($changes | Where-Object { $_.path -notin @($launcher, $activity) }).Count) { throw 'Unexpected third generated input difference.' }

    $arguments = @('-cp', "$engine/Tools/gradle/lib/gradle-launcher-9.3.1.jar", 'org.gradle.launcher.GradleMain',
        '-Dorg.gradle.jvmargs=-Xmx1536m', '--offline', '--no-daemon', '--max-workers=1', '--no-configuration-cache', ':launcher:assembleDebug')
    $info = [Diagnostics.ProcessStartInfo]::new()
    $info.FileName = "$engine/OpenJDK/bin/java.exe"
    $info.Arguments = $arguments -join ' '
    $info.WorkingDirectory = $generated
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $info.RedirectStandardError = $true
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    $stdout = [IO.File]::Open("$output/Gradle.stdout.log", 'CreateNew', 'Write', 'ReadWrite')
    $stderr = [IO.File]::Open("$output/Gradle.stderr.log", 'CreateNew', 'Write', 'ReadWrite')
    try {
        if (-not $process.Start()) { throw 'Standalone incremental Gradle did not start.' }
        $tasks = [Threading.Tasks.Task[]]@($process.StandardOutput.BaseStream.CopyToAsync($stdout), $process.StandardError.BaseStream.CopyToAsync($stderr))
        Write-Json "$output/PackagingLaunch.json" @{ pid = $process.Id; utc = $start.ToString('o'); arguments = $arguments; project = $generated; versionCode = 32 }
        Write-Output "Build063B incremental Gradle PID $($process.Id)"
        $process.WaitForExit()
        [Threading.Tasks.Task]::WaitAll($tasks)
        $exit = $process.ExitCode
    } finally { $stdout.Dispose(); $stderr.Dispose(); $process.Dispose() }
    if ($exit -ne 0 -or [IO.File]::ReadAllText("$output/Gradle.stdout.log") -notmatch 'BUILD SUCCESSFUL') { throw "Incremental Gradle failed $exit" }
    & python3.14 $freeze verify $generated $frozen
    if ($LASTEXITCODE -ne 0) { throw 'B generated inputs changed during Gradle packaging.' }
    if (-not (Test-Path -LiteralPath $preparedApk) -or (Get-Item -LiteralPath $preparedApk).LastWriteTimeUtc -lt $start) { throw 'Fresh B APK required.' }
    $hash = Sha $preparedApk
    Move-Item -LiteralPath $preparedApk -Destination $apk
    if ((Sha $apk) -ne $hash) { throw 'Renaming the B APK changed its bytes.' }
} finally {
    foreach ($original in $seen.Values) {
        [IO.File]::WriteAllBytes($original.path, [IO.File]::ReadAllBytes($original.backup))
        [IO.File]::SetCreationTimeUtc($original.path, $original.created)
        [IO.File]::SetLastWriteTimeUtc($original.path, $original.written)
        $file = Get-Item -LiteralPath $original.path
        if ((Sha $original.path) -ne $original.sha256 -or $file.CreationTimeUtc -ne $original.created -or $file.LastWriteTimeUtc -ne $original.written) { throw "Original A bytes or dates changed $($original.path)" }
    }
    & python3.14 $freeze verify $generated "$base/GeneratedGradleInputs.json"
    if ($LASTEXITCODE -ne 0) { throw 'The full A generated manifest was not restored.' }
    Write-Json "$output/Restoration.json" @{ generatedInputsRestored = $true; aMutableOutputMetadataRestored = $true;
        androidToolPreferencesRestored = $aRestore.androidToolPreferencesRestored; cloneProductionGuardsRestored = $aRestore.cloneProductionGuardsRestored;
        canonicalProjectMutated = $false }
}

Write-Json "$output/GeneratedDelta.json" @{ status = 'PASS_LEVEL63_QA_ONLY_GRAPHICS_DELTA'; soleInputChanges = $delta;
    aApkSHA256 = $aIdentity.sha256; aGeneratedInputsSHA256 = (Sha "$base/GeneratedGradleInputs.json"); bGeneratedInputsSHA256 = (Sha $frozen);
    aRuntimeReused = $true; defaultPlayerGraphics = 'OpenGL ES'; generatedInputsRestoredToA = $true }
Write-Json "$output/BuildReceipt.json" @{ status = 'PASS_ANDROID_QA_BUILD'; allowedLevel = 63; versionCode = 32;
    unity = $aIdentity.projectionEngine; canonicalEngine = $aIdentity.canonicalEngine; errors = 0; loggedErrors = 0;
    scriptingBackend = 'Mono'; architecture = 'armeabi-v7a'; apk = $apk; sha256 = $hash; bytes = (Get-Item -LiteralPath $apk).Length;
    processExitCode = $exit; processExitCodeObserved = $true; packagingMethod = 'incremental_qa_android_activity_graphics_default';
    sourceManifestSHA256 = $aIdentity.sourceManifestSHA256; generatedInputsSHA256 = (Sha $frozen); generatedDeltaSHA256 = (Sha "$output/GeneratedDelta.json") }
& "$PSScriptRoot/Verify-Level63Apk.ps1" -RunLabel Build063B
