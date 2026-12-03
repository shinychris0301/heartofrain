param([ValidatePattern('^Build055[A-Za-z0-9]+$')][string]$RunLabel='Build055C')
$ErrorActionPreference='Stop'
$root='E:/Projects/Heart_of_the_Rain';$work='E:/HOTR_BuildTemp/ChapterTwo20261123';$project=$work+'/Game'
$generated=[IO.Path]::GetFullPath($project+'/Library/Bee/Android/Prj/IL2CPP/Gradle')
if($generated -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Library\Bee\Android\Prj\IL2CPP\Gradle'){throw 'Unexpected generated QA project.'}
if(@(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'").Count -ne 0){throw 'Standalone packaging requires every Unity Editor to have exited.'}
$upstream=$root+'/Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build055B'
$output=$root+'/Verification/Campaign/Chapter2Draft/ReferenceParity/Android/'+$RunLabel
$apk=$work+'/GoldenHeart_Level055_'+$RunLabel+'.apk';$utf8=[Text.UTF8Encoding]::new($false)
if(Test-Path -LiteralPath $apk){throw 'Fresh external APK filename required.'}
$preflight=Get-Content -LiteralPath ($upstream+'/ProbePreflight.json') -Raw -Encoding UTF8|ConvertFrom-Json
$restored=Get-Content -LiteralPath ($upstream+'/Restoration.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($preflight.status -ne 'PASS_LEVEL55_PROBE_PREFLIGHT' -or $preflight.checks -ne 42173 -or -not $restored.androidToolPreferencesRestored -or -not $restored.cloneProductionGuardsRestored){throw 'Exact qualified B preflight/restoration required.'}
$manifest=Get-Content -LiteralPath ($generated+'/launcher/src/main/AndroidManifest.xml') -Raw -Encoding UTF8
$launcher=Get-Content -LiteralPath ($generated+'/launcher/build.gradle') -Raw -Encoding UTF8
if($launcher -notmatch 'versionCode\s+12' -or $launcher -notmatch 'com\.hotr\.chaptertwo20261123'){throw 'Existing generated Level55 code12 package must remain unchanged.'}
New-Item -ItemType Directory -Force -Path $output,($output+'/FrozenHarness')|Out-Null
foreach($name in @('ProbePreflight.json','PreparedInputs.json','ProductionSourceManifest.json','CanonicalSourceManifest.json','CloneOnlyInputs.json','Restoration.json','AndroidToolPreferencesBefore.json','AndroidToolPreferencesAfter.json')){Copy-Item -LiteralPath ($upstream+'/'+$name) -Destination ($output+'/'+$name)}
foreach($directory in @('FrozenHarness','FrozenNativeInputs')){Copy-Item -LiteralPath ($upstream+'/'+$directory) -Destination $output -Recurse -Force}
foreach($name in @('Package-Level55GeneratedGradle.ps1','Freeze-Level55GeneratedProject.py')){Copy-Item -LiteralPath ($PSScriptRoot+'/'+$name) -Destination ($output+'/FrozenHarness/'+$name)}
$sourceManifest=$output+'/ProductionSourceManifest.json'
if((Get-FileHash -LiteralPath $sourceManifest).Hash.ToLowerInvariant() -ne '9277c9af5b8ce31fb76b2c37ca8e2b67f97d7735723885c25cf471db486f3993'){throw 'Frozen production93 epoch changed.'}
$production=Get-Content -LiteralPath $sourceManifest -Raw -Encoding UTF8|ConvertFrom-Json
foreach($entry in $production.files){if((Get-FileHash -LiteralPath ($root+'/'+$entry.path)).Hash.ToLowerInvariant() -ne $entry.sha256){throw ('Frozen production input changed: '+$entry.path)}}
$env:TEMP=$work+'/Temp';$env:TMP=$env:TEMP;$env:PYTHONPYCACHEPREFIX=$work+'/PythonCache'
$engine='E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer'
$env:JAVA_HOME=$engine+'/OpenJDK';$env:GRADLE_USER_HOME='E:/HOTR_FontGradleCache';$env:ANDROID_HOME=$engine+'/SDK';$env:ANDROID_USER_HOME=$work+'/AndroidUser'
$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
$frozen=$output+'/GeneratedGradleInputs.json'
Write-Output ('Freezing exact generated B project inputs for '+$RunLabel+'; no Editor will launch.')
& python3.14 ($PSScriptRoot+'/Freeze-Level55GeneratedProject.py') capture $generated $frozen
if($LASTEXITCODE -ne 0){throw 'Generated inputs could not be frozen.'}
$start=[DateTime]::UtcNow
$arguments=@('-cp',($engine+'/Tools/gradle/lib/gradle-launcher-9.3.1.jar'),'org.gradle.launcher.GradleMain','-Dorg.gradle.jvmargs=-Xmx1536m','--offline','--no-daemon','--max-workers=1','--no-configuration-cache',':launcher:assembleDebug')
[IO.File]::WriteAllText($output+'/PackagingLaunch.json',([pscustomobject]@{scope='Lower-memory standalone packaging of exact B generated project; no Editor, SDK or OS change.';upstream='Build055B';versionCode=12;generatedProject=$generated;java=$engine+'/OpenJDK/bin/java.exe';arguments=$arguments;temp=$env:TEMP;gradleUserHome=$env:GRADLE_USER_HOME;utc=$start.ToString('o')}|ConvertTo-Json -Depth 4),$utf8)
$process=Start-Process -FilePath ($engine+'/OpenJDK/bin/java.exe') -ArgumentList $arguments -WorkingDirectory $generated -WindowStyle Hidden -PassThru -RedirectStandardOutput ($output+'/Gradle.stdout.log') -RedirectStandardError ($output+'/Gradle.stderr.log')
Write-Output ('Standalone Level55 packaging started PID '+$process.Id+'; log '+$output+'/Gradle.stdout.log')
$process.WaitForExit()
if($process.ExitCode -ne 0){throw ('Standalone Gradle failed: '+$process.ExitCode)}
& python3.14 ($PSScriptRoot+'/Freeze-Level55GeneratedProject.py') verify $generated $frozen
if($LASTEXITCODE -ne 0){throw 'Gradle changed a frozen project input.'}
$built=$generated+'/launcher/build/outputs/apk/debug/launcher-debug.apk'
if(-not (Test-Path -LiteralPath $built) -or (Get-Item -LiteralPath $built).LastWriteTimeUtc -lt $start){throw 'A newly generated APK is required; historical outputs cannot be reused.'}
Copy-Item -LiteralPath $built -Destination $apk
$hash=(Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne (Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash.ToLowerInvariant()){throw 'External APK copy hash mismatch.'}
$warningCount=@(Select-String -LiteralPath ($output+'/Gradle.stdout.log'),($output+'/Gradle.stderr.log') -Pattern '^WARNING:|^w:').Count
$receipt=[pscustomobject]@{status='PASS_ANDROID_QA_BUILD';error='';unity='6000.3.27f1';package='com.hotr.chaptertwo20261123';apk=$apk;sha256=$hash;bytes=(Get-Item -LiteralPath $apk).Length;allowedLevel=55;versionCode=12;levels=100;errors=0;loggedErrors=0;warnings=$warningCount;revision='level55-vault-turtles-v1';packagingMethod='standalone_offline_gradle_1536m_one_worker_after_editor_exit';scope='Lower-memory packaging of the exact frozen Unity6-generated B project and IL2CPP binaries after B passed42173 preflight but failed to start its4GB Gradle JVM. No new Editor/buildpipeline pass is claimed; B failure retained. Production93/native inputs unchanged; C changes no shared preferences or clone provider guards.';upstream='Build055B';upstreamPreflightSHA256=(Get-FileHash -LiteralPath ($upstream+'/ProbePreflight.json')).Hash.ToLowerInvariant();generatedInputsSHA256=(Get-FileHash -LiteralPath $frozen).Hash.ToLowerInvariant();sourceManifestSHA256=(Get-FileHash -LiteralPath $sourceManifest).Hash.ToLowerInvariant()}
[IO.File]::WriteAllText($output+'/BuildReceipt.json',($receipt|ConvertTo-Json -Depth 4),$utf8)
$receipt|ConvertTo-Json
