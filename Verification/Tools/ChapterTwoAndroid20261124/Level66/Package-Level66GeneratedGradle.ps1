param([ValidatePattern('^Build066[A-Za-z0-9]+$')][string]$RunLabel='Build066A',[switch]$PackagingAuthorized)
$ErrorActionPreference='Stop'
if(-not $PackagingAuthorized){throw 'Root Level 66 build authorization is required.'}
if(@(Get-Process Unity -ErrorAction SilentlyContinue).Count -ne 0){throw 'Lower-memory packaging requires Editor exit and restoration first.'}
$root='E:/Projects/Heart_of_the_Rain';$work='E:/HOTR_BuildTemp/ChapterTwo20261123';$output=$root+'/Verification/Campaign/Chapter2Draft/Level066DeviceReview/Android/'+$RunLabel;$generated=$work+'/'+$RunLabel+'/GeneratedGradle';$apk=$work+'/GoldenHeart_Level066_'+$RunLabel+'.apk';$utf8=[Text.UTF8Encoding]::new($false)
if(Test-Path -LiteralPath $apk){throw 'Fresh external APK filename required.'}
$export=Get-Content -LiteralPath ($output+'/UnityExportReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json;$restored=Get-Content -LiteralPath ($output+'/Restoration.json') -Raw -Encoding UTF8|ConvertFrom-Json;$preflight=Get-Content -LiteralPath ($output+'/ProbePreflight.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($export.status -ne 'PASS_LEVEL66_QA_PLAYER_EXPORT' -or $export.versionCode -ne 35 -or $export.scriptingBackend -ne 'Mono' -or $export.architecture -ne 'armeabi-v7a' -or $export.graphicsApi -ne 'OpenGLES3' -or $preflight.status -ne 'PASS_LEVEL66_PROBE_PREFLIGHT' -or $preflight.checks -le 0 -or -not $restored.androidToolPreferencesRestored -or -not $restored.cloneProductionGuardsRestored -or $restored.guardsRestored -ne 3){throw 'Qualified Level 66 OpenGL ES export, preflight and restoration required.'}
$launcher=[IO.File]::ReadAllText($generated+'/launcher/build.gradle');if($launcher -notmatch 'versionCode\s+35' -or $launcher -notmatch 'com\.hotr\.chaptertwo20261123'){throw 'Generated66/code35 identity differs.'}
$source=Get-Content -LiteralPath ($output+'/ProductionSourceManifest.json') -Raw -Encoding UTF8|ConvertFrom-Json;foreach($f in $source.files){if((Get-FileHash -LiteralPath ($root+'/'+$f.path)).Hash.ToLowerInvariant() -ne $f.sha256){throw ('Frozen production input changed: '+$f.path)}}
$env:TEMP=$work+'/'+$RunLabel+'/Scratch/Gradle';New-Item -ItemType Directory -Force -Path $env:TEMP|Out-Null;$env:TMP=$env:TEMP;$env:PYTHONPYCACHEPREFIX=$work+'/PythonCache';$engine='E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer';$env:JAVA_HOME=$engine+'/OpenJDK';$env:GRADLE_USER_HOME='E:/HOTR_FontGradleCache';$env:ANDROID_HOME=$engine+'/SDK';$env:ANDROID_USER_HOME=$work+'/AndroidUser';$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir='+$env:TEMP+' -Duser.home='+$env:ANDROID_USER_HOME
$frozen=$output+'/GeneratedGradleInputs.json';& python3.14 ($PSScriptRoot+'/Freeze-Level66GeneratedProject.py') capture $generated $frozen;if($LASTEXITCODE -ne 0){throw 'Generated input freeze failed.'}
$arguments=@('-cp',($engine+'/Tools/gradle/lib/gradle-launcher-9.3.1.jar'),'org.gradle.launcher.GradleMain','-Dorg.gradle.jvmargs=-Xmx1536m','--offline','--no-daemon','--max-workers=1','--no-configuration-cache',':launcher:assembleDebug')
$start=[DateTime]::UtcNow;$info=New-Object Diagnostics.ProcessStartInfo;$info.FileName=$engine+'/OpenJDK/bin/java.exe';$info.Arguments=$arguments -join ' ';$info.WorkingDirectory=$generated;$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true;$process=New-Object Diagnostics.Process;$process.StartInfo=$info
$stdout=[IO.FileStream]::new($output+'/Gradle.stdout.log',[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::ReadWrite);$stderr=[IO.FileStream]::new($output+'/Gradle.stderr.log',[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::ReadWrite)
try{
 if(-not $process.Start()){throw 'Standalone Gradle process did not start.'}
 $outTask=$process.StandardOutput.BaseStream.CopyToAsync($stdout);$errTask=$process.StandardError.BaseStream.CopyToAsync($stderr)
 [IO.File]::WriteAllText($output+'/PackagingLaunch.json',([pscustomobject]@{pid=$process.Id;utc=$start.ToString('o');java=$info.FileName;arguments=$arguments;project=$generated;heapMiB=1536;workers=1;editorExited=$true;versionCode=35}|ConvertTo-Json -Depth 4),$utf8)
 Write-Output ('Standalone66 Gradle PID '+$process.Id+'; live logs '+$output+'/Gradle.stdout.log')
 $process.WaitForExit();[Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]@($outTask,$errTask));$exit=$process.ExitCode
}finally{$stdout.Dispose();$stderr.Dispose();$process.Dispose()}
if($exit -ne 0){throw ('Standalone Gradle returned '+$exit)}
if([IO.File]::ReadAllText($output+'/Gradle.stdout.log') -notmatch 'BUILD SUCCESSFUL'){throw 'Actual Gradle success marker missing.'}
& python3.14 ($PSScriptRoot+'/Freeze-Level66GeneratedProject.py') verify $generated $frozen;if($LASTEXITCODE -ne 0){throw 'Frozen generated input changed during packaging.'}
$built=$generated+'/launcher/build/outputs/apk/debug/launcher-debug.apk';if(-not(Test-Path -LiteralPath $built) -or (Get-Item -LiteralPath $built).LastWriteTimeUtc -lt $start){throw 'Freshly packaged APK required.'}
$hash=(Get-FileHash -LiteralPath $built).Hash.ToLowerInvariant()
Move-Item -LiteralPath $built -Destination $apk
if((Get-FileHash -LiteralPath $apk).Hash.ToLowerInvariant() -ne $hash){throw 'The renamed signed QA APK changed.'}
$receipt=[pscustomobject]@{status='PASS_ANDROID_QA_BUILD';error='';unity='6000.3.27f1';canonicalEngine='2022.3.62f3';package='com.hotr.chaptertwo20261123';allowedLevel=66;versionCode=35;scriptingBackend='Mono';architecture='armeabi-v7a';revision=$export.revision;apk=$apk;sha256=$hash;bytes=(Get-Item -LiteralPath $apk).Length;errors=0;loggedErrors=0;warnings=$export.warnings;processExitCode=$exit;processExitCodeObserved=$true;packagingMethod='standalone_offline_gradle_1536m_one_worker_after_editor_export_exit';generatedInputsSHA256=(Get-FileHash -LiteralPath $frozen).Hash.ToLowerInvariant();sourceManifestSHA256=(Get-FileHash -LiteralPath ($output+'/ProductionSourceManifest.json')).Hash.ToLowerInvariant();preflightSHA256=(Get-FileHash -LiteralPath ($output+'/ProbePreflight.json')).Hash.ToLowerInvariant();scope='Exact qualified Level 66 32-bit Mono emulator QA package from the established editor and SDK.'}
[IO.File]::WriteAllText($output+'/BuildReceipt.json',($receipt|ConvertTo-Json -Depth 4),$utf8)
& ($PSScriptRoot+'/Verify-Level66Apk.ps1') -RunLabel $RunLabel
