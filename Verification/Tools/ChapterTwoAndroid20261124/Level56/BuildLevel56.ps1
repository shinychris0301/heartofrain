param(
 [ValidatePattern('^Build056[A-Za-z0-9]+$')][string]$RunLabel='Build056E',
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-f0-9]{64}$')][string]$ExpectedSourceManifestSHA256,
 [string]$NativeDirectory='E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Reference/Level56Review/Native',
 [switch]$PreparationAuthorized,[switch]$PrepareOnly,[switch]$BuildAuthorized
)
$ErrorActionPreference='Stop'
if(-not $PreparationAuthorized){throw 'Root must explicitly release current native/source freeze before any clone preparation.'}
if(-not $PrepareOnly -and -not $BuildAuthorized){throw 'Explicit root native/visual handoff and Android build authorization are required.'}
$root='E:\Projects\Heart_of_the_Rain';$work='E:\HOTR_BuildTemp\ChapterTwo20261123';$project=$work+'\Game';$source=$root+'\Unity\Assets';$target=$project+'\Assets'
$engine='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe';$tools=Split-Path $engine
$tools+='\Data\PlaybackEngines\AndroidPlayer';$utf8=[Text.UTF8Encoding]::new($false)
$output=$root+'\Verification\Campaign\Chapter2Draft\ReferenceParity\Android\'+$RunLabel
$generated=$work+'\'+$RunLabel+'\GeneratedGradle'
$native=[IO.Path]::GetFullPath($NativeDirectory)
if($native -ne $root+'\Verification\Campaign\Chapter2Reference\Level56Review\Native' -or [IO.Path]::GetFullPath($target) -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets'){throw 'Unexpected canonical/native/isolated target.'}
if(@(Get-Process Unity -ErrorAction SilentlyContinue).Count -ne 0){throw 'Another Editor owns the lease; clone preparation/build cannot run.'}
if(-not(Test-Path -LiteralPath $engine) -or -not(Test-Path -LiteralPath ($project+'\Library')) -or -not(Test-Path -LiteralPath ($work+'\qa-debug.keystore'))){throw 'Existing qualified Unity6 projection/cache/debug identity required; no upgrades or new certificate.'}
if((Test-Path -LiteralPath ($output+'\PreparedInputs.json')) -or (Test-Path -LiteralPath $generated)){throw 'Fresh preparation/export label required; preserve historical candidate bytes.'}
$manifest=$root+'\Verification\Campaign\Chapter2Draft\Level056DeviceReview\SourceManifest.json'
if((Get-FileHash -LiteralPath $manifest).Hash.ToLowerInvariant() -ne $ExpectedSourceManifestSHA256){throw 'Current qualified source epoch changed.'}
$production=Get-Content -LiteralPath $manifest -Raw -Encoding UTF8|ConvertFrom-Json
foreach($f in $production.files){$path=[IO.Path]::GetFullPath($root+'\'+$f.path);if(-not $path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $f.sha256){throw ('Qualified source input changed: '+$f.path)}}
New-Item -ItemType Directory -Force -Path $output,($output+'\FrozenHarness'),($output+'\FrozenNativeInputs'),($work+'\Temp'),($work+'\GiCache'),($work+'\AndroidUser')|Out-Null
$env:TEMP=$work+'\Temp';$env:TMP=$env:TEMP;$env:PYTHONPYCACHEPREFIX=$work+'\PythonCache'
Copy-Item -LiteralPath $manifest -Destination ($output+'\ProductionSourceManifest.json')
$caseInputs=@($native+'\Coverage.json');if(Test-Path -LiteralPath ($native+'\ComponentScenarios.json')){$caseInputs+=($native+'\ComponentScenarios.json')}
& python3.14 ($PSScriptRoot+'\Check-Level56PacketSchema.py') --definition ($source+'\HeartOfTheRain\M47\Data\Levels\C02_L056.json') --routes ($native+'\CurrentReplays.json') --stage ($native+'\StageCoverage.json') --windows ($native+'\StageRenderWindows.json') --motion ($native+'\MotionCoverage.json') --cases @caseInputs --source-manifest $manifest --merged-output ($output+'\FrozenNativeInputs\CheckedCases.json') --receipt ($output+'\PacketSchemaCheck.json')
if($LASTEXITCODE -ne 0){throw 'Strict typed source/route/case/stage validation failed.'}
& python3.14 ($PSScriptRoot+'\Build-Level56PlanCoverage.py') --native $native --cases ($output+'\FrozenNativeInputs\CheckedCases.json') --output ($output+'\FrozenNativeInputs\StagePlanCoverage.json') --archive ($output+'\FrozenNativePlanInputs') --receipt ($output+'\NativePlanBinding.json')
if($LASTEXITCODE -ne 0){throw 'Complete original native plan/raw-turn binding failed.'}
$observed=$root+'\Verification\Campaign\Chapter2Reference\Level56Review\Device\Build056B\SourceSignatureFailure_e64d3534a74a4cc2999b84f2a38e259f_230edba22ca644a985d7557bcd07869e_12.json'
if((Get-FileHash -LiteralPath $observed).Hash.ToLowerInvariant() -ne 'a4e40ffa8b9cca7a02a9832fb88dc127a4a8370a2e357badcce10bb1a62901a3'){throw 'Frozen observed B plan control changed.'}
New-Item -ItemType Directory -Force -Path ($output+'\FrozenDiagnosticInputs')|Out-Null
Copy-Item -LiteralPath $observed -Destination ($output+'\FrozenDiagnosticInputs\ObservedSource12.json')
$beamObserved=$root+'\Verification\Campaign\Chapter2Reference\Level56Review\Device\Build056C\SourceSignatureFailure_d98b1eefa7b847b4bff3b173dc94b4ca_b7baada432f947678039f72ce063e0b0_16.json'
if((Get-FileHash -LiteralPath $beamObserved).Hash.ToLowerInvariant() -ne 'ea9bbae32d01651b346e01e02baa53a759a2a88448e97a32e9ce78c1dd6de6ea'){throw 'Frozen observed C beam control changed.'}
Copy-Item -LiteralPath $beamObserved -Destination ($output+'\FrozenDiagnosticInputs\ObservedSource16.json')
& python3.14 ($PSScriptRoot+'\Build-Level56AndroidProjection.py') --native-plans ($output+'\FrozenNativeInputs\StagePlanCoverage.json') --output ($output+'\FrozenNativeInputs\AndroidProjection.json') --archive ($output+'\ReviewedAndroidProjectionInputs') --receipt ($output+'\AndroidProjectionBinding.json')
if($LASTEXITCODE -ne 0){throw 'Independently reviewed immutable Android projection binding failed.'}
$baseline=$root+'\Verification\Campaign\Chapter2Draft\ReferenceParity\Android\Build055C\CanonicalSourceManifest.json'
& python3.14 ($PSScriptRoot+'\BuildLevel56Support.py') revision-sync $source $target $baseline ($output+'\CanonicalSourceManifest.json')
if($LASTEXITCODE -ne 0){throw 'Current source/clone/GUID revision sync failed.'}
$review=$target+'\HeartOfTheRain\Verification\ChapterTwoAndroid20261124\Level56'
New-Item -ItemType Directory -Force -Path $review,($review+'\Editor')|Out-Null
$added=@()
foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'ChapterTwoAndroid56*.cs'){
 $editor=$file.Name -in @('ChapterTwoAndroid56Build.cs','ChapterTwoAndroid56Preflight.cs')
 $destination=Join-Path $(if($editor){$review+'\Editor'}else{$review}) $file.Name
 Copy-Item -LiteralPath $file.FullName -Destination $destination
 Copy-Item -LiteralPath $file.FullName -Destination ($output+'\FrozenHarness\'+$file.Name)
 $added+=$destination
}
Copy-Item -LiteralPath ($native+'\CurrentReplays.json') -Destination ($review+'\CheckedRoutes.json')
Copy-Item -LiteralPath ($native+'\StageCoverage.json') -Destination ($review+'\CheckedStages.json')
Copy-Item -LiteralPath ($native+'\StageRenderWindows.json') -Destination ($review+'\CheckedWindows.json')
Copy-Item -LiteralPath ($native+'\MotionCoverage.json') -Destination ($review+'\CheckedMotion.json')
Copy-Item -LiteralPath ($output+'\FrozenNativeInputs\CheckedCases.json') -Destination ($review+'\CheckedCases.json')
Copy-Item -LiteralPath ($output+'\FrozenNativeInputs\StagePlanCoverage.json') -Destination ($review+'\CheckedPlans.json')
Copy-Item -LiteralPath ($output+'\FrozenNativeInputs\AndroidProjection.json') -Destination ($review+'\CheckedProjection.json')
$added+=@(($review+'\CheckedRoutes.json'),($review+'\CheckedStages.json'),($review+'\CheckedCases.json'),($review+'\CheckedWindows.json'),($review+'\CheckedMotion.json'),($review+'\CheckedPlans.json'),($review+'\CheckedProjection.json'))
foreach($file in Get-ChildItem -LiteralPath $native -Filter '*.json'){Copy-Item -LiteralPath $file.FullName -Destination ($output+'\FrozenNativeInputs\'+$file.Name)}
Copy-Item -LiteralPath ($source+'\HeartOfTheRain\M47\Data\Levels\C02_L056.json') -Destination ($output+'\FrozenNativeInputs\C02_L056.json')
$rows=@();foreach($path in $added){$meta=$path+'.meta';if(-not(Test-Path -LiteralPath $meta)){$importer=if($path.EndsWith('.cs')){"MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"}else{"TextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"};[IO.File]::WriteAllText($meta,"fileFormatVersion: 2`nguid: "+[Guid]::NewGuid().ToString('N')+"`n"+$importer,$utf8)};$rows+=[pscustomobject]@{path=$path.Substring($project.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();guid=[regex]::Match([IO.File]::ReadAllText($meta),'guid: ([a-f0-9]{32})').Groups[1].Value}}
foreach($f in Get-ChildItem -LiteralPath $PSScriptRoot -File|Where-Object {$_.Name -notlike 'Audit-Level56*'}){Copy-Item -LiteralPath $f.FullName -Destination ($output+'\FrozenHarness\'+$f.Name)}
[IO.File]::WriteAllText($output+'\PreparedInputs.json',([pscustomobject]@{utc=[DateTime]::UtcNow.ToString('o');allowedLevel=56;versionCode=17;revision='level56-emerald-flower-floor-v1';sourceManifestSHA256=$ExpectedSourceManifestSHA256;additions=$rows;editorLaunched=$false;cloneGuardsMutated=$false;sharedAndroidPreferencesMutated=$false;generatedProject=$generated}|ConvertTo-Json -Depth 8),$utf8)
if($PrepareOnly){Write-Output 'Prepared56 source projection only; no guards/preferences mutation, Editor or ADB.';exit 0}
$guards=@();$preferencesCaptured=$false;$restored=$false
try{
 & python3.14 ($PSScriptRoot+'\BuildLevel56Support.py') snapshot-tools ($output+'\AndroidToolPreferencesBefore.json')
 if($LASTEXITCODE -ne 0){throw 'Cannot snapshot typed shared Android preferences.'};$preferencesCaptured=$true
 foreach($relative in @('HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs','HeartOfTheRain\App\ServerGameplay\Editor\StagingServerBuild104.cs','HeartOfTheRain\App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
  $path=$target+'\'+$relative;$text=[IO.File]::ReadAllText($path);$selected=$relative.EndsWith('SdkCheckoutBuild125.cs');$anchor=if($selected){'public static bool GuardIfSelected(BuildReport report){'}else{'internal static void Guard(BuildReport report){'}
  if(-not $text.Contains($anchor)){throw ('Exact guard anchor missing: '+$relative)}
  $saved=$output+'\GuardBackup\'+$relative;New-Item -ItemType Directory -Force -Path (Split-Path $saved)|Out-Null;Copy-Item -LiteralPath $path -Destination $saved
  $guards+=[pscustomobject]@{path=$path;saved=$saved;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()};$branch=if($selected){'return true;'}else{'return;'}
  [IO.File]::WriteAllText($path,$text.Replace($anchor,$anchor+"`n            if(HeartOfTheRain.Verification.ChapterTwoAndroid56Build.IsReviewBuild(report))"+$branch),$utf8)
 }
 $settings=$project+'\ProjectSettings\ProjectSettings.asset';$text=[IO.File]::ReadAllText($settings);$pattern='(?m)^  scriptingDefineSymbols:\r?\n(?:    .*\r?\n)*';if([regex]::Matches($text,$pattern).Count -ne 1){throw 'Exact clone define block required.'};Copy-Item -LiteralPath $settings -Destination ($output+'\ProjectionProjectSettings.before.asset');[IO.File]::WriteAllText($settings,[regex]::Replace($text,$pattern,"  scriptingDefineSymbols:`n    Android: HOTR_INTERNAL_LEVEL_PREVIEW264`n"),$utf8)
 [IO.File]::WriteAllText($project+'\Assets\csc.rsp',"-define:HOTR_INTERNAL_LEVEL_PREVIEW264`n",$utf8)
 [IO.File]::WriteAllText($output+'\CloneOnlyInputs.json',([pscustomobject]@{allowedLevel=56;versionCode=17;revision='level56-emerald-flower-floor-v1';additions=$rows;guards=$guards}|ConvertTo-Json -Depth 8),$utf8)
 $env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache';$env:ANDROID_HOME=$tools+'\SDK';$env:ANDROID_USER_HOME=$work+'\AndroidUser';$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
 $env:HOTR_CHAPTER_TWO_ANDROID_BUILD='1';$env:HOTR_CHAPTER_TWO_ANDROID_OUTPUT=$output;$env:HOTR_CHAPTER_TWO_ANDROID_GENERATED=$generated;$env:HOTR_BUILD_CHANNEL=$null;$env:HOTR_VK_ID_ANDROID_ENABLED=$null
 $arguments='-batchmode -nographics -quit -buildTarget Android -giCustomCacheLocation "'+$work+'\GiCache" -projectPath "'+$project+'" -executeMethod HeartOfTheRain.Verification.ChapterTwoAndroid56Build.Run -logFile "'+$output+'\Unity.log"'
 [IO.File]::WriteAllText($output+'\EditorLaunch.json',([pscustomobject]@{executable=$engine;arguments=$arguments;giCustomCacheLocation=$work+'\GiCache';temp=$env:TEMP;gradleUserHome=$env:GRADLE_USER_HOME;allowedLevel=56;versionCode=17}|ConvertTo-Json),$utf8)
 $process=Start-Process -FilePath $engine -ArgumentList $arguments -PassThru -WindowStyle Hidden
 Write-Output ('Unity6 Level56 export started PID '+$process.Id+'; log '+$output+'\Unity.log')
 $null=$process.Handle;$process.WaitForExit();$process.Refresh();$exit=$process.ExitCode
 if($null -ne $exit -and $exit -ne 0){throw ('Unity export failed: '+$exit)}
 $receipt=Get-Content -LiteralPath ($output+'\UnityExportReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($receipt.status -ne 'PASS_LEVEL56_QA_PLAYER_EXPORT' -or $receipt.allowedLevel -ne 56 -or $receipt.versionCode -ne 17){throw 'Exact56 export receipt did not pass.'}
 Write-Output 'PASS_LEVEL56_EDITOR_EXPORT; exit and restore before separate1536MiB/one-worker Gradle packaging.'
}finally{
 try{if($preferencesCaptured){& python3.14 ($PSScriptRoot+'\BuildLevel56Support.py') restore-tools ($output+'\AndroidToolPreferencesBefore.json') ($output+'\AndroidToolPreferencesAfter.json');if($LASTEXITCODE -ne 0){throw 'Shared Android preference restoration failed.'};$restored=$true}}
 finally{foreach($g in $guards){Copy-Item -LiteralPath $g.saved -Destination $g.path -Force;if((Get-FileHash -LiteralPath $g.path).Hash.ToLowerInvariant() -ne $g.sha256){throw 'Clone guard restoration failed.'}};[IO.File]::WriteAllText($output+'\Restoration.json',([pscustomobject]@{androidToolPreferencesRestored=$restored;cloneProductionGuardsRestored=$true;guardsRestored=$guards.Count;canonicalProjectMutated=$false}|ConvertTo-Json),$utf8)}
}
