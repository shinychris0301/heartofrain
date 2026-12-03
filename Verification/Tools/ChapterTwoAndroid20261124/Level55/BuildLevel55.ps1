param(
    [ValidatePattern('^[A-Za-z0-9]+$')][string]$RunLabel = 'Build055B',
    [Parameter(Mandatory = $true)][string]$RetryRoutes,
    [Parameter(Mandatory = $true)][string[]]$FixtureSets,
    [ValidatePattern('^[a-f0-9]{64}$')][string]$ExpectedSourceManifestSHA256='9277c9af5b8ce31fb76b2c37ca8e2b67f97d7735723885c25cf471db486f3993',
    [switch]$PrepareOnly,
    [switch]$ReusePrepared,
    [switch]$BuildAuthorized
)
$ErrorActionPreference = 'Stop'
if(-not $PrepareOnly -and -not $BuildAuthorized){throw 'Root native/capture freeze and explicit BuildAuthorized are required before any Editor launch.'}
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\..'))
$work = 'E:\HOTR_BuildTemp\ChapterTwo20261123'
$project = [IO.Path]::GetFullPath((Join-Path $work 'Game'))
$source = [IO.Path]::GetFullPath((Join-Path $root 'Unity\Assets'))
$target = [IO.Path]::GetFullPath((Join-Path $project 'Assets'))
$engine = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
$tools = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$output = Join-Path $root ('Verification\Campaign\Chapter2Draft\ReferenceParity\Android\' + $RunLabel)
$apk = Join-Path $work ('GoldenHeart_Level055_' + $RunLabel + '.apk')
$utf8 = [Text.UTF8Encoding]::new($false)

# The mirror can remove stale clone files. Resolve and constrain its target
# before invoking robocopy /MIR; the canonical tree is always the source.
if ($project -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game' -or
    $target -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets' -or
    -not $target.StartsWith($project + '\', [StringComparison]::OrdinalIgnoreCase) -or
    -not $source.StartsWith('E:\Projects\Heart_of_the_Rain\Unity\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Resolved source/mirror target escaped the explicit isolated E: workspace.'
}
if (-not (Test-Path -LiteralPath $engine) -or -not (Test-Path -LiteralPath (Join-Path $project 'Library'))) {
    throw 'Existing qualified Unity6 engine/cache projection required; no engine installation or upgrade is performed.'
}
if (Test-Path -LiteralPath $apk) { throw 'A fresh APK filename is required.' }
$retrySource = [IO.Path]::GetFullPath($RetryRoutes)
if (-not $retrySource.StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $retrySource)) {
    throw 'Existing qualified retry routes on E: are required.'
}
$primarySource = $retrySource
$fixtureSources=@($FixtureSets|ForEach-Object {[IO.Path]::GetFullPath($_)})
foreach($inputPath in $fixtureSources) {
    if(-not $inputPath.StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $inputPath)) {throw 'Current55 native fixture exports on E: are required.'}
}
$probeText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'ChapterTwoAndroidProbe.cs'))
if (-not $probeText.Contains('checkedRetryReplays') -or -not $probeText.Contains('run55')) {
    throw 'The frozen interactive Level55-only probe is required; the superseded fifty-opening template is not buildable here.'
}
$retryData = Get-Content -LiteralPath $retrySource -Raw -Encoding UTF8 | ConvertFrom-Json
if (@($retryData.runs).Count -ne 3 -or @($retryData.runs | Where-Object {$_.level -ne 55}).Count -ne 0) {
    throw 'Exactly three native-qualified Level55 replay runs are required.'
}
foreach ($required in @('SDK\platforms\android-36\android.jar', 'NDK\source.properties', 'OpenJDK\bin\keytool.exe', 'Tools\gradle\lib\gradle-launcher-9.3.1.jar')) {
    if (-not (Test-Path -LiteralPath (Join-Path $tools $required))) { throw ('Existing pinned tool missing: ' + $required) }
}
New-Item -ItemType Directory -Force -Path $output,(Join-Path $work 'Temp'),(Join-Path $work 'GiCache'),(Join-Path $work 'AndroidUser') | Out-Null
$productionManifest=Join-Path $root 'Verification\Campaign\Chapter2Draft\Level055DeviceReview\SourceManifest.json'
if((Get-FileHash -LiteralPath $productionManifest -Algorithm SHA256).Hash.ToLowerInvariant() -ne $ExpectedSourceManifestSHA256){throw 'The explicitly qualified Level55 production source epoch changed.'}
$productionInputs=Get-Content -LiteralPath $productionManifest -Raw -Encoding UTF8|ConvertFrom-Json
foreach($entry in $productionInputs.files){
    $canonicalInput=[IO.Path]::GetFullPath((Join-Path $root $entry.path))
    if(-not $canonicalInput.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $canonicalInput -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw ('Qualified production input changed or escaped the project: '+$entry.path)}
}
Copy-Item -LiteralPath $productionManifest -Destination (Join-Path $output 'ProductionSourceManifest.json') -Force
Write-Output ('Verified frozen Level55 production inputs: '+@($productionInputs.files).Count+'; source SHA '+$ExpectedSourceManifestSHA256)
$env:TEMP = Join-Path $work 'Temp'; $env:TMP = $env:TEMP
$env:PYTHONPYCACHEPREFIX = Join-Path $work 'PythonCache'
$support = Join-Path $PSScriptRoot 'BuildLevel55Support.py'
if ($ReusePrepared) {
    $baseline = Join-Path $root 'Verification\Campaign\Chapter2Draft\ReferenceParity\Android\Build054C\CanonicalSourceManifest.json'
    & python3.14 $support revision-sync $source $target $baseline (Join-Path $output 'CanonicalSourceManifest.json')
} else {
    $cloneLog = Join-Path $output 'CanonicalAssetsSync.log'
    & robocopy $source $target /MIR /R:1 /W:1 /NFL /NDL /NP /LOG:$cloneLog
    if ($LASTEXITCODE -ge 8) { throw ('Canonical Assets synchronization failed: ' + $LASTEXITCODE) }
    & python3.14 $support manifest $source $target (Join-Path $output 'CanonicalSourceManifest.json')
}
if ($LASTEXITCODE -ne 0) { throw 'Frozen canonical/clone SHA256 verification failed.' }
$settings = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
$settingsText = [IO.File]::ReadAllText($settings)
$definePattern = '(?m)^  scriptingDefineSymbols:\r?\n(?:    .*\r?\n)*'
if ([regex]::Matches($settingsText, $definePattern).Count -ne 1) { throw 'Exact clone scripting-define block required.' }
Copy-Item -LiteralPath $settings -Destination (Join-Path $output 'ProjectionProjectSettings.before.asset') -Force
[IO.File]::WriteAllText($settings, [regex]::Replace($settingsText, $definePattern, "  scriptingDefineSymbols:`n    Android: HOTR_INTERNAL_LEVEL_PREVIEW264`n"), $utf8)
Write-Output 'Cleared inherited optional provider defines in clone ProjectSettings before Editor compilation.'

$review = Join-Path $target 'HeartOfTheRain\Verification\ChapterTwoAndroid20261123'
New-Item -ItemType Directory -Force -Path $review,(Join-Path $review 'Editor') | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidPowerItemProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidPowerItemProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidCabinetProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidCabinetProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidCornerProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidCornerProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidVaultProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidVaultProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidItemOwnershipProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidItemOwnershipProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidVaultWindowsProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidVaultWindowsProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidBornSourceProbe.cs') -Destination (Join-Path $review 'ChapterTwoAndroidBornSourceProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidBuild.cs') -Destination (Join-Path $review 'Editor\ChapterTwoAndroidBuild.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ChapterTwoAndroidProbeVerification.cs') -Destination (Join-Path $review 'Editor\ChapterTwoAndroidProbeVerification.cs') -Force
Copy-Item -LiteralPath $primarySource -Destination (Join-Path $review 'CheckedReplays.json') -Force
Copy-Item -LiteralPath $retrySource -Destination (Join-Path $review 'CheckedRetryReplays.json') -Force
& python3.14 $support merge-fixtures @fixtureSources (Join-Path $source 'HeartOfTheRain\M47\Data\Levels\C02_L055.json') (Join-Path $review 'CheckedTurtleFixtures.json')
if($LASTEXITCODE -ne 0){throw 'Exact current Turtle fixture merge failed.'}
$frozenInputs=Join-Path $output 'FrozenNativeInputs'
New-Item -ItemType Directory -Force -Path $frozenInputs|Out-Null
Copy-Item -LiteralPath $primarySource -Destination (Join-Path $frozenInputs 'AuthoredAndRetryReplays.json') -Force
for($index=0;$index -lt $fixtureSources.Count;$index++) {
    Copy-Item -LiteralPath $fixtureSources[$index] -Destination (Join-Path $frozenInputs ('FixtureSet'+$index+'.json')) -Force
}
Copy-Item -LiteralPath (Join-Path $review 'CheckedTurtleFixtures.json') -Destination (Join-Path $frozenInputs 'CheckedTurtleFixtures.json') -Force
Copy-Item -LiteralPath (Join-Path $source 'HeartOfTheRain\M47\Data\Levels\C02_L055.json') -Destination (Join-Path $frozenInputs 'C02_L055.json') -Force
foreach($fixtureInput in $fixtureSources){
    $fixturePacket=Get-Content -LiteralPath $fixtureInput -Raw -Encoding UTF8|ConvertFrom-Json
    if($fixturePacket.status -eq 'PASS_LEVEL55_QUEUED_ITEM_METADATA_SUPPLEMENT'){
        Copy-Item -LiteralPath (Join-Path (Split-Path $fixtureInput) 'Verification.json') -Destination (Join-Path $frozenInputs 'QueuedMetadataVerification.json') -Force
    }
}
$additions = @()
foreach ($path in @((Join-Path $review 'ChapterTwoAndroidProbe.cs'),(Join-Path $review 'ChapterTwoAndroidPowerItemProbe.cs'),(Join-Path $review 'ChapterTwoAndroidCabinetProbe.cs'),(Join-Path $review 'ChapterTwoAndroidCornerProbe.cs'),(Join-Path $review 'ChapterTwoAndroidVaultProbe.cs'),(Join-Path $review 'ChapterTwoAndroidItemOwnershipProbe.cs'),(Join-Path $review 'ChapterTwoAndroidVaultWindowsProbe.cs'),(Join-Path $review 'ChapterTwoAndroidBornSourceProbe.cs'),(Join-Path $review 'Editor\ChapterTwoAndroidBuild.cs'),(Join-Path $review 'Editor\ChapterTwoAndroidProbeVerification.cs'),(Join-Path $review 'CheckedReplays.json'),(Join-Path $review 'CheckedRetryReplays.json'),(Join-Path $review 'CheckedTurtleFixtures.json'))) {
    $metaExists = Test-Path -LiteralPath ($path + '.meta')
    $guid = if ($metaExists) { [regex]::Match([IO.File]::ReadAllText($path + '.meta'), 'guid: ([a-f0-9]{32})').Groups[1].Value } else { [Guid]::NewGuid().ToString('N') }
    $importer = if ($path.EndsWith('.cs')) { "MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" } else { "TextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    if (-not $metaExists) { [IO.File]::WriteAllText(($path + '.meta'), ("fileFormatVersion: 2`nguid: " + $guid + "`n" + $importer), $utf8) }
    $additions += [pscustomobject]@{path=$path.Substring($project.Length+1).Replace([char]92,[char]47);sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();guid=$guid}
}

[IO.File]::WriteAllText((Join-Path $output 'PreparedInputs.json'),([pscustomobject]@{
    scope='Input snapshot before guard/preferences mutation or Editor launch; subsequent build receipts are separate.';
    utc=[DateTime]::UtcNow.ToString('o');allowedLevel=55;revision='level55-vault-turtles-v1';versionCode=12;additions=$additions;
    cloneGuardsMutated=$false;sharedAndroidPreferencesMutated=$false;editorLaunched=$false
}|ConvertTo-Json -Depth 6),$utf8)
if($PrepareOnly) {
    Write-Output 'Prepared current Level55-only clone sources/payloads; no guards/preferences changed and no Editor launched.'
    exit 0
}

$guardPaths = @('HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs',
    'HeartOfTheRain\App\ServerGameplay\Editor\StagingServerBuild104.cs',
    'HeartOfTheRain\App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')
$guardOriginals = @()
foreach ($relative in $guardPaths) {
    $path = Join-Path $target $relative
    $text = [IO.File]::ReadAllText($path)
    $selected = $relative.EndsWith('SdkCheckoutBuild125.cs')
    $anchor = if ($selected) {'public static bool GuardIfSelected(BuildReport report){'} else {'internal static void Guard(BuildReport report){'}
    if (-not $text.Contains($anchor)) { throw ('Exact isolated guard anchor missing: ' + $relative) }
    $saved = Join-Path $output ('GuardBackup\' + $relative)
    New-Item -ItemType Directory -Force -Path (Split-Path $saved) | Out-Null
    Copy-Item -LiteralPath $path -Destination $saved -Force
    $guardOriginals += [pscustomobject]@{path=$path;saved=$saved;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()}
    $branch = if ($selected) {'return true;'} else {'return;'}
    [IO.File]::WriteAllText($path, $text.Replace($anchor, $anchor + "`n            if(HeartOfTheRain.Verification.ChapterTwoAndroidBuild.IsReviewBuild(report))" + $branch), $utf8)
}
[IO.File]::WriteAllText((Join-Path $project 'Assets\csc.rsp'), "-define:HOTR_INTERNAL_LEVEL_PREVIEW264`n", $utf8)
[IO.File]::WriteAllText((Join-Path $output 'CloneOnlyInputs.json'), ([pscustomobject]@{
    allowedLevel=55; revision='level55-vault-turtles-v1';versionCode=12;package='com.hotr.chaptertwo20261123'; additions=$additions;
    guards=$guardOriginals; primaryRoutesSHA256=(Get-FileHash -LiteralPath $primarySource).Hash.ToLowerInvariant();
    retryRoutesSHA256=(Get-FileHash -LiteralPath $retrySource).Hash.ToLowerInvariant()
} | ConvertTo-Json -Depth 6), $utf8)
# Only two exact stale generated Java files are removed. The absolute targets
# are checked against this clone's generated Gradle root before any deletion.
$staleBridge = Join-Path $project 'Library\Bee\Android\Prj\IL2CPP\Gradle\unityLibrary\src\main\java\io\appmetrica\adrevenueadapter\plugin\unity'
$excludedJava = @()
foreach ($name in @('AdRevenueAdapterProxy.java', 'AdRevenueDeserializer.java')) {
    $path = [IO.Path]::GetFullPath((Join-Path $staleBridge $name))
    if (-not $path.StartsWith($project + '\Library\Bee\Android\Prj\IL2CPP\Gradle\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected generated Java cleanup target.' }
    if (Test-Path -LiteralPath $path) {
        $saved = Join-Path $output ('ExcludedGeneratedJava\' + $name)
        New-Item -ItemType Directory -Force -Path (Split-Path $saved) | Out-Null
        Copy-Item -LiteralPath $path -Destination $saved -Force
        $excludedJava += [pscustomobject]@{path=$path;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();backup=$saved;reason='Stale generated provider Java; absent from current Assets and compiled IL2CPP adapter references.'}
        Remove-Item -LiteralPath $path -Force
    }
}
[IO.File]::WriteAllText((Join-Path $output 'ExcludedGeneratedJava.json'), (ConvertTo-Json -InputObject @($excludedJava) -Depth 4), $utf8)
& python3.14 $support snapshot-tools (Join-Path $output 'AndroidToolPreferencesBefore.json')
if ($LASTEXITCODE -ne 0) { throw 'Cannot snapshot raw Android tool preferences.' }
$env:TEMP = Join-Path $work 'Temp'; $env:TMP = $env:TEMP
$env:GRADLE_USER_HOME = 'E:\HOTR_FontGradleCache'
$env:ANDROID_HOME = Join-Path $tools 'SDK'; $env:ANDROID_USER_HOME = Join-Path $work 'AndroidUser'
$env:JAVA_TOOL_OPTIONS = '-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
$env:HOTR_CHAPTER_TWO_ANDROID_BUILD = '1'
$env:HOTR_CHAPTER_TWO_ANDROID_OUTPUT = $output; $env:HOTR_CHAPTER_TWO_ANDROID_APK = $apk
$env:HOTR_BUILD_CHANNEL = $null; $env:HOTR_VK_ID_ANDROID_ENABLED = $null
$process = $null
try {
    $keyPath = Join-Path $work 'qa-debug.keystore'
    if (-not (Test-Path -LiteralPath $keyPath)) {
        $arguments = '-genkeypair -keystore "' + $keyPath + '" -storepass android -keypass android -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 1000 -dname "CN=Android Debug,O=Android,C=US"'
        $keyProcess = Start-Process -FilePath (Join-Path $tools 'OpenJDK\bin\keytool.exe') -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $output 'DebugKey.stdout.txt') -RedirectStandardError (Join-Path $output 'DebugKey.stderr.txt')
        if ($keyProcess.ExitCode -ne 0) { throw 'E: QA debug certificate creation failed.' }
    }
    if (@(Get-Process Unity -ErrorAction SilentlyContinue).Count -ne 0) { throw 'Another Unity Editor is active; respect the shared Editor lease.' }
    $arguments = '-batchmode -nographics -quit -buildTarget Android -giCustomCacheLocation "' + (Join-Path $work 'GiCache') + '" -projectPath "' + $project + '" -executeMethod HeartOfTheRain.Verification.ChapterTwoAndroidBuild.Run -logFile "' + (Join-Path $output 'Unity.log') + '"'
    [IO.File]::WriteAllText((Join-Path $output 'EditorLaunch.json'),([pscustomobject]@{
        executable=$engine;arguments=$arguments;giCacheFolder=(Join-Path $work 'GiCache');
        temp=$env:TEMP;gradleUserHome=$env:GRADLE_USER_HOME;allowedLevel=55;versionCode=12
    }|ConvertTo-Json),$utf8)
    $process = Start-Process -FilePath $engine -ArgumentList $arguments -PassThru -WindowStyle Hidden
    Write-Output ('Unity6 Level55-only QA build started, PID ' + $process.Id + '. Log: ' + (Join-Path $output 'Unity.log'))
    $process.WaitForExit()
    $process.Refresh()
    if ($process.ExitCode -ne 0) { throw ('QA Editor failed with exit ' + $process.ExitCode + '; inspect Unity.log.') }
    $receipt = Get-Content -LiteralPath (Join-Path $output 'BuildReceipt.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($receipt.status -ne 'PASS_ANDROID_QA_BUILD' -or $receipt.allowedLevel -ne 55 -or -not (Test-Path -LiteralPath $apk)) { throw 'Level55-only APK receipt did not pass.' }
    Write-Output ('PASS_ANDROID_LEVEL55_QA_BUILD: ' + $apk)
} finally {
    $preferencesRestored = $false
    try {
        & python3.14 $support restore-tools (Join-Path $output 'AndroidToolPreferencesBefore.json') (Join-Path $output 'AndroidToolPreferencesAfter.json')
        if ($LASTEXITCODE -ne 0) { throw 'Shared Android tool preference restoration failed.' }
        $preferencesRestored = $true
    } finally {
        foreach ($guard in $guardOriginals) {
            Copy-Item -LiteralPath $guard.saved -Destination $guard.path -Force
            if ((Get-FileHash -LiteralPath $guard.path).Hash.ToLowerInvariant() -ne $guard.sha256) { throw 'Clone production guard restoration failed.' }
        }
        [IO.File]::WriteAllText((Join-Path $output 'Restoration.json'), ([pscustomobject]@{androidToolPreferencesRestored=$preferencesRestored;cloneProductionGuardsRestored=$true;canonicalProjectMutated=$false} | ConvertTo-Json), $utf8)
    }
    Write-Output 'Restored shared Android tool preferences and clone production guards.'
}
