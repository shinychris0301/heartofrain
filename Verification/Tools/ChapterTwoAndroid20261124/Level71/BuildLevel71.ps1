param(
 [ValidatePattern('^Build071[A-Za-z0-9]+$')][string]$RunLabel='Build071A',
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-f0-9]{64}$')][string]$ExpectedSourceManifestSHA256,
 [string]$NativeDirectory='E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Draft/Level071DeviceReview/Native',
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-f0-9]{64}$')][string]$ExpectedNativeReplaySHA256,
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-f0-9]{64}$')][string]$ExpectedNativeReportSHA256,
 [switch]$BuildAuthorized
)
$ErrorActionPreference='Stop'
if(-not $BuildAuthorized){throw 'The Level 71 native and isolated build lease must be released before export.'}
$root='E:\Projects\Heart_of_the_Rain';$work='E:\HOTR_BuildTemp\ChapterTwo20261123';$project=$work+'\Game';$source=$root+'\Unity\Assets';$target=$project+'\Assets'
$engine='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe';$tools=Split-Path $engine
$tools+='\Data\PlaybackEngines\AndroidPlayer';$utf8=[Text.UTF8Encoding]::new($false)
$chapter=$root+'\Verification\Campaign\Chapter2Draft'
$reviewRoot=$chapter+'\Level071DeviceReview'
$priorReview=$chapter+'\Level070DeviceReview'
$output=$reviewRoot+'\Android\'+$RunLabel
$generated=$work+'\'+$RunLabel+'\GeneratedGradle'
$native=[IO.Path]::GetFullPath($NativeDirectory)
if($native -ne $reviewRoot+'\Native' -or [IO.Path]::GetFullPath($target) -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets'){throw 'Unexpected canonical/native/isolated target.'}
if(@(Get-Process Unity -ErrorAction SilentlyContinue).Count -ne 0){throw 'Another Editor owns the lease; clone preparation/build cannot run.'}
if(-not(Test-Path -LiteralPath $engine) -or -not(Test-Path -LiteralPath ($project+'\Library')) -or -not(Test-Path -LiteralPath ($work+'\qa-debug.keystore'))){throw 'Existing qualified Unity6 projection/cache/debug identity required; no upgrades or new certificate.'}
if((Test-Path -LiteralPath ($output+'\PreparedInputs.json')) -or (Test-Path -LiteralPath $generated)){throw 'Fresh preparation/export label required; preserve historical candidate bytes.'}
$manifest=$reviewRoot+'\SourceManifest.json'
if((Get-FileHash -LiteralPath $manifest).Hash.ToLowerInvariant() -ne $ExpectedSourceManifestSHA256){throw 'Current qualified source epoch changed.'}
$production=Get-Content -LiteralPath $manifest -Raw -Encoding UTF8|ConvertFrom-Json
foreach($f in $production.files){$path=[IO.Path]::GetFullPath($root+'\'+$f.path);if(-not $path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $f.sha256){throw ('Qualified source input changed: '+$f.path)}}
$routes=$native+'\CurrentReplays.json'
$verification=$native+'\Verification.json'
if((Get-FileHash -LiteralPath $routes).Hash.ToLowerInvariant() -ne $ExpectedNativeReplaySHA256){throw 'Native route bytes changed after qualification.'}
if((Get-FileHash -LiteralPath $verification).Hash.ToLowerInvariant() -ne $ExpectedNativeReportSHA256){throw 'Native report bytes changed after qualification.'}
$nativeReport=Get-Content -LiteralPath $verification -Raw -Encoding UTF8|ConvertFrom-Json
if($nativeReport.status -ne 'PASS_LEVEL71_NATIVE_MODEL' -or $nativeReport.definitionSHA256 -ne $production.definitionSHA256 -or $nativeReport.sourceManifestSHA256 -ne $ExpectedSourceManifestSHA256){throw 'Native model qualification does not bind the current Level 71 source.'}
$candidateRoot=$work+'\'+$RunLabel
if(-not(Test-Path -LiteralPath $candidateRoot)){New-Item -ItemType Directory -Path $candidateRoot|Out-Null}
& compact.exe /C /I /Q $candidateRoot | Out-Null
if($LASTEXITCODE -ne 0 -or -not((Get-Item -LiteralPath $candidateRoot).Attributes -band [IO.FileAttributes]::Compressed)){throw 'Candidate root must inherit NTFS compression before Unity builds.'}
if((Get-PSDrive E).Free -lt 2GB){throw 'At least 2 GiB verified free is required for the Mono QA export and package.'}
$approvalPath=$priorReview+'\Approval\OwnerApproval.json'
$approval=Get-Content -LiteralPath $approvalPath -Raw -Encoding UTF8|ConvertFrom-Json
if($approval.status -ne 'OWNER_APPROVED_LEVEL_70' -or $approval.authorizedNextLevel -ne 71 -or $approval.build -ne 'Build070G' -or $approval.versionCode -ne 46 -or (Get-FileHash -LiteralPath $approval.apk).Hash.ToLowerInvariant() -ne $approval.apkSHA256){throw 'Preserve the exact approved Level 70 installer before staging Level 71.'}
New-Item -ItemType Directory -Force -Path $output,($output+'\FrozenHarness'),($output+'\FrozenNativeInputs'),($work+'\Temp'),($work+'\GiCache'),($work+'\AndroidUser')|Out-Null
$env:TEMP=$work+'\'+$RunLabel+'\Scratch\Unity';New-Item -ItemType Directory -Force -Path $env:TEMP|Out-Null;$env:TMP=$env:TEMP;$env:PYTHONPYCACHEPREFIX=$work+'\PythonCache'
Copy-Item -LiteralPath $manifest -Destination ($output+'\ProductionSourceManifest.json')
$priorBuild=$priorReview+'\CameraBindingReview\ArtReview\EffectReview\Android\Build070G'
$priorIdentity=Get-Content -LiteralPath ($priorBuild+'\ApkIdentity.json') -Raw -Encoding UTF8|ConvertFrom-Json
$priorApkSHA256='e77bd93aa20b3c1cf555ff3e046bd21c44734df83ae2beae9a016958f785b5c3'
if($priorIdentity.versionCode -ne 46 -or $priorIdentity.sha256 -ne $priorApkSHA256 -or (Get-FileHash -LiteralPath $priorIdentity.apk).Hash.ToLowerInvariant() -ne $priorApkSHA256){throw 'Preserve the exact previous Level 71 installer before staging Lantern Court.'}
$baseline=$priorBuild+'\CanonicalSourceManifest.json'
if((Get-FileHash -LiteralPath $baseline).Hash.ToLowerInvariant() -ne 'd8931c8ae884e5981581c0bd822b61606f40f9350212f1585f5fc612b6313ee1'){throw 'Previous Level 71 source baseline differs.'}
$fixedTools=@($engine,($tools+'\SDK\platforms\android-36\android.jar'),($tools+'\SDK\build-tools\36.0.0\aapt.exe'),($tools+'\SDK\build-tools\36.0.0\lib\apksigner.jar'),($tools+'\OpenJDK\bin\java.exe'),($tools+'\Tools\gradle\lib\gradle-launcher-9.3.1.jar'),($tools+'\Variations\mono\Development\Libs\armeabi-v7a\libunity.so'))
$toolRows=@(foreach($tool in $fixedTools){$file=Get-Item -LiteralPath $tool;[pscustomobject]@{path=$file.FullName;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()}})
[IO.File]::WriteAllText($output+'\ToolchainAndApprovedLevel70.json',([pscustomobject]@{canonicalEngine='2022.3.62f3';projectionEngine='6000.3.27f1';graphicsApi='OpenGLES3';gradleUserHome='E:/HOTR_FontGradleCache';isolation=$project;tools=$toolRows;baselineManifestSHA256=(Get-FileHash -LiteralPath $baseline).Hash.ToLowerInvariant();approved70Apk=$approval.apk;approved70ApkSHA256=$approval.apkSHA256;ownerApproval70SHA256=(Get-FileHash -LiteralPath $approvalPath).Hash.ToLowerInvariant();prior70Apk=$priorIdentity.apk;prior70ApkSHA256=$priorApkSHA256}|ConvertTo-Json -Depth 8),$utf8)
Copy-Item -LiteralPath $routes -Destination ($output+'\FrozenNativeInputs\CurrentReplays.json')
Copy-Item -LiteralPath $verification -Destination ($output+'\FrozenNativeInputs\Verification.json')
$nativeReceiptPath=$native+'\NativeReceipt.json'
$nativeReceipt=Get-Content -LiteralPath $nativeReceiptPath -Raw -Encoding UTF8|ConvertFrom-Json
if($nativeReceipt.sourceManifestSHA256 -ne $ExpectedSourceManifestSHA256 -or $nativeReceipt.modelReport.sha256 -ne $ExpectedNativeReportSHA256 -or $nativeReceipt.replays.sha256 -ne $ExpectedNativeReplaySHA256){throw 'Canonical Level 71 receipt differs from export inputs.'}
Copy-Item -LiteralPath $nativeReceiptPath -Destination ($output+'\FrozenNativeInputs\NativeReceipt.json')
Copy-Item -LiteralPath ($PSScriptRoot+'\..\Level56\BuildLevel56Support.py') -Destination ($output+'\FrozenHarness\SharedBuildSupport.py')
& python3.14 ($PSScriptRoot+'\BuildLevel71Support.py') revision-sync $source $target $baseline ($output+'\CanonicalSourceManifest.json')
if($LASTEXITCODE -ne 0){throw 'Current source/clone/GUID revision sync failed.'}
$expectedRevision=@(
 'Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs',
 'Assets/HeartOfTheRain/M46/Runtime/CoveredFloorPropagation409.cs',
 'Assets/HeartOfTheRain/M46/Runtime/M46AtlasBank.cs',
 'Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/SyrupBottle.png',
 'Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/SyrupBottle_HP1.png',
 'Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/SyrupBottle_HP2.png',
 'Assets/HeartOfTheRain/M47/Data/Levels/C02_L071.json',
 'Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs',
 'Assets/HeartOfTheRain/M48/Runtime/ChapterTwoReferencePresentation.cs',
 'Assets/HeartOfTheRain/M48/Runtime/ChapterTwoReferenceSourcesPure.cs'
)
$previous=Get-Content -LiteralPath $baseline -Raw -Encoding UTF8 | ConvertFrom-Json
$projection=Get-Content -LiteralPath ($output+'\CanonicalSourceManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$old=@{};foreach($file in $previous.files){$old[$file.path]=$file.sha256}
$changed=@($projection.files | Where-Object {$old[$_.path] -ne $_.sha256})
if($projection.status -ne 'PASS_CANONICAL_REVISION_SYNC' -or $changed.Count -ne $expectedRevision.Count -or
   @($changed|Where-Object {$_.path -notin $expectedRevision}).Count -or
   @($projection.copiedFiles|Where-Object {$_ -notin $expectedRevision}).Count){throw 'The projection differs from the pinned bottle and board inputs.'}
foreach($file in $changed){if(@($production.files|Where-Object {$_.path -eq ('Unity/'+$file.path) -and $_.sha256 -eq $file.sha256}).Count -ne 1){throw ('Unpinned projection input '+$file.path)}}
$imageInput='HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/SyrupBottle.png'
$approvedImage=$production.files | Where-Object {$_.path -eq ('Unity/Assets/'+$imageInput)}
if(@($approvedImage).Count -ne 1){throw 'The Syrup Bottle HUD reference artwork must be pinned.'}
New-Item -ItemType Directory -Force -Path ($output+'\FrozenArtwork')|Out-Null
$frozenImage=$output+'\FrozenArtwork\SyrupBottle.png'
Copy-Item -LiteralPath ($source+'/'+$imageInput) -Destination $frozenImage
if((Get-FileHash -LiteralPath $frozenImage).Hash.ToLowerInvariant() -ne $approvedImage.sha256){throw 'The Syrup Bottle HUD reference artwork differs from the source pin.'}
$review=$target+'\HeartOfTheRain\Verification\ChapterTwoAndroid20261124\Level71'
New-Item -ItemType Directory -Force -Path $review,($review+'\Editor')|Out-Null
$added=@()
foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'ChapterTwoAndroid71A*.cs'){
 $editor=$file.Name -eq 'ChapterTwoAndroid71ABuild.cs'
 $destination=Join-Path $(if($editor){$review+'\Editor'}else{$review}) $file.Name
 Copy-Item -LiteralPath $file.FullName -Destination $destination
 Copy-Item -LiteralPath $file.FullName -Destination ($output+'\FrozenHarness\'+$file.Name)
 $added+=$destination
}
Copy-Item -LiteralPath $routes -Destination ($review+'\CheckedRoutes.json')
$added+=($review+'\CheckedRoutes.json')
Copy-Item -LiteralPath ($source+'\HeartOfTheRain\M47\Data\Levels\C02_L071.json') -Destination ($output+'\FrozenNativeInputs\C02_L071.json')
$rows=@();foreach($path in $added){$meta=$path+'.meta';if(-not(Test-Path -LiteralPath $meta)){$importer=if($path.EndsWith('.cs')){"MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"}else{"TextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"};[IO.File]::WriteAllText($meta,"fileFormatVersion: 2`nguid: "+[Guid]::NewGuid().ToString('N')+"`n"+$importer,$utf8)};$rows+=[pscustomobject]@{path=$path.Substring($project.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();guid=[regex]::Match([IO.File]::ReadAllText($meta),'guid: ([a-f0-9]{32})').Groups[1].Value}}
foreach($name in @('BuildLevel71.ps1','BuildLevel71Support.py','Package-Level71GeneratedGradle.ps1','Package-Level71UsingLevel68Cache.py','Verify-Level71Apk.ps1','Freeze-Level71GeneratedProject.py','Invoke-Level71Qa.py','Freeze-Level71DeviceEvidence.py')){Copy-Item -LiteralPath ($PSScriptRoot+'\'+$name) -Destination ($output+'\FrozenHarness\'+$name)}
Copy-Item -LiteralPath ($PSScriptRoot+'\..\Level59\Level59Storage.py') -Destination ($output+'\FrozenHarness\SharedStorageGuard.py')
[IO.File]::WriteAllText($output+'\PreparedInputs.json',([pscustomobject]@{utc=[DateTime]::UtcNow.ToString('o');allowedLevel=71;versionCode=47;revision='level71-syrup-crate-rainwater-mono-v1';sourceManifestSHA256=$ExpectedSourceManifestSHA256;additions=$rows;editorLaunched=$false;cloneGuardsMutated=$false;sharedAndroidPreferencesMutated=$false;generatedProject=$generated}|ConvertTo-Json -Depth 8),$utf8)
$guards=@();$preferencesCaptured=$false;$restored=$false
try{
 & python3.14 ($PSScriptRoot+'\BuildLevel71Support.py') snapshot-tools ($output+'\AndroidToolPreferencesBefore.json')
 if($LASTEXITCODE -ne 0){throw 'Cannot snapshot typed shared Android preferences.'};$preferencesCaptured=$true
 foreach($relative in @('HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs','HeartOfTheRain\App\ServerGameplay\Editor\StagingServerBuild104.cs','HeartOfTheRain\App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
  $path=$target+'\'+$relative;$text=[IO.File]::ReadAllText($path);$selected=$relative.EndsWith('SdkCheckoutBuild125.cs');$anchor=if($selected){'public static bool GuardIfSelected(BuildReport report){'}else{'internal static void Guard(BuildReport report){'}
  if(-not $text.Contains($anchor)){throw ('Exact guard anchor missing: '+$relative)}
  $saved=$output+'\GuardBackup\'+$relative;New-Item -ItemType Directory -Force -Path (Split-Path $saved)|Out-Null;Copy-Item -LiteralPath $path -Destination $saved
  $guards+=[pscustomobject]@{path=$path;saved=$saved;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()};$branch=if($selected){'return true;'}else{'return;'}
  [IO.File]::WriteAllText($path,$text.Replace($anchor,$anchor+"`n            if(HeartOfTheRain.Verification.ChapterTwoAndroid71ABuild.IsReviewBuild(report))"+$branch),$utf8)
 }
 $settings=$project+'\ProjectSettings\ProjectSettings.asset';$text=[IO.File]::ReadAllText($settings);$pattern='(?m)^  scriptingDefineSymbols:\r?\n(?:    .*\r?\n)*';if([regex]::Matches($text,$pattern).Count -ne 1){throw 'Exact clone define block required.'};Copy-Item -LiteralPath $settings -Destination ($output+'\ProjectionProjectSettings.before.asset');[IO.File]::WriteAllText($settings,[regex]::Replace($text,$pattern,"  scriptingDefineSymbols:`n    Android: HOTR_INTERNAL_LEVEL_PREVIEW264`n"),$utf8)
 [IO.File]::WriteAllText($project+'\Assets\csc.rsp',"-define:HOTR_INTERNAL_LEVEL_PREVIEW264`n",$utf8)
 [IO.File]::WriteAllText($output+'\CloneOnlyInputs.json',([pscustomobject]@{allowedLevel=71;versionCode=47;revision='level71-syrup-crate-rainwater-mono-v1';additions=$rows;guards=$guards}|ConvertTo-Json -Depth 8),$utf8)
 $env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache';$env:ANDROID_HOME=$tools+'\SDK';$env:ANDROID_USER_HOME=$work+'\AndroidUser';$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir='+$env:TEMP+' -Duser.home='+$env:ANDROID_USER_HOME
 $env:HOTR_CHAPTER_TWO_ANDROID_BUILD='1';$env:HOTR_CHAPTER_TWO_ANDROID_OUTPUT=$output;$env:HOTR_CHAPTER_TWO_ANDROID_GENERATED=$generated;$env:HOTR_BUILD_CHANNEL=$null;$env:HOTR_VK_ID_ANDROID_ENABLED=$null
 $arguments='-batchmode -nographics -quit -buildTarget Android -giCustomCacheLocation "'+$work+'\GiCache" -projectPath "'+$project+'" -executeMethod HeartOfTheRain.Verification.ChapterTwoAndroid71ABuild.Run -logFile "'+$output+'\Unity.log"'
 [IO.File]::WriteAllText($output+'\EditorLaunch.json',([pscustomobject]@{executable=$engine;arguments=$arguments;giCustomCacheLocation=$work+'\GiCache';temp=$env:TEMP;gradleUserHome=$env:GRADLE_USER_HOME;allowedLevel=71;versionCode=47}|ConvertTo-Json),$utf8)
 $process=Start-Process -FilePath $engine -ArgumentList $arguments -PassThru -WindowStyle Hidden
 Write-Output ('Unity6 Level71 export started PID '+$process.Id+'; log '+$output+'\Unity.log')
 $null=$process.Handle;$process.WaitForExit();$process.Refresh();$exit=$process.ExitCode
 if($null -ne $exit -and $exit -ne 0){throw ('Unity export failed: '+$exit)}
 $receipt=Get-Content -LiteralPath ($output+'\UnityExportReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($receipt.status -ne 'PASS_LEVEL71_QA_PLAYER_EXPORT' -or $receipt.allowedLevel -ne 71 -or $receipt.versionCode -ne 47){throw 'Level 71 export receipt did not pass.'}
 Write-Output 'PASS_LEVEL71_EDITOR_EXPORT; exit and restore before separate1536MiB/one-worker Gradle packaging.'
}finally{
 try{if($preferencesCaptured){& python3.14 ($PSScriptRoot+'\BuildLevel71Support.py') restore-tools ($output+'\AndroidToolPreferencesBefore.json') ($output+'\AndroidToolPreferencesAfter.json');if($LASTEXITCODE -ne 0){throw 'Shared Android preference restoration failed.'};$restored=$true}}
 finally{foreach($g in $guards){Copy-Item -LiteralPath $g.saved -Destination $g.path -Force;if((Get-FileHash -LiteralPath $g.path).Hash.ToLowerInvariant() -ne $g.sha256){throw 'Clone guard restoration failed.'}};[IO.File]::WriteAllText($output+'\Restoration.json',([pscustomobject]@{androidToolPreferencesRestored=$restored;cloneProductionGuardsRestored=$true;guardsRestored=$guards.Count;canonicalProjectMutated=$false}|ConvertTo-Json),$utf8)}
}
