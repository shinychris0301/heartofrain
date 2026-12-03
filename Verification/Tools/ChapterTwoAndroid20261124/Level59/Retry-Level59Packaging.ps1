param([ValidatePattern('^Build059[A-Za-z0-9]+$')][string]$RunLabel='Build059A',[switch]$PackagingAuthorized)
$ErrorActionPreference='Stop'
if(-not $PackagingAuthorized){throw 'Root current59 build authorization is required.'}
if(@(Get-Process Unity -ErrorAction SilentlyContinue).Count -ne 0){throw 'Lower-memory packaging requires Editor exit and restoration first.'}
$root='E:/Projects/Heart_of_the_Rain';$work='E:/HOTR_BuildTemp/ChapterTwo20261123';$output=$root+'/Verification/Campaign/Chapter2Draft/Level059DeviceReview/Android/'+$RunLabel;$generated=$work+'/'+$RunLabel+'/GeneratedGradle';$apk=$work+'/GoldenHeart_Level059_'+$RunLabel+'.apk';$utf8=[Text.UTF8Encoding]::new($false)
if(Test-Path -LiteralPath $apk){throw 'Fresh external APK filename required.'}
$export=Get-Content -LiteralPath ($output+'/UnityExportReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json;$restored=Get-Content -LiteralPath ($output+'/Restoration.json') -Raw -Encoding UTF8|ConvertFrom-Json;$preflight=Get-Content -LiteralPath ($output+'/ProbePreflight.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($export.status -ne 'PASS_LEVEL59_QA_PLAYER_EXPORT' -or $export.versionCode -ne 23 -or $preflight.status -ne 'PASS_LEVEL59_PROBE_PREFLIGHT' -or $preflight.checks -le 0 -or -not $restored.androidToolPreferencesRestored -or -not $restored.cloneProductionGuardsRestored -or $restored.guardsRestored -ne 3){throw 'Qualified exact59 export/preflight/restoration required.'}
$launcher=[IO.File]::ReadAllText($generated+'/launcher/build.gradle');if($launcher -notmatch 'versionCode\s+23' -or $launcher -notmatch 'com\.hotr\.chaptertwo20261123'){throw 'Generated59/code23 identity differs.'}
$source=Get-Content -LiteralPath ($output+'/ProductionSourceManifest.json') -Raw -Encoding UTF8|ConvertFrom-Json;foreach($f in $source.files){if((Get-FileHash -LiteralPath ($root+'/'+$f.path)).Hash.ToLowerInvariant() -ne $f.sha256){throw ('Frozen production input changed: '+$f.path)}}
$env:TEMP=$work+'/Temp';$env:TMP=$env:TEMP;$env:PYTHONPYCACHEPREFIX=$work+'/PythonCache';$engine='E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer';$env:JAVA_HOME=$engine+'/OpenJDK';$env:GRADLE_USER_HOME='E:/HOTR_FontGradleCache';$env:ANDROID_HOME=$engine+'/SDK';$env:ANDROID_USER_HOME=$work+'/AndroidUser';$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
$frozen=$output+'/GeneratedGradleInputs.json'
$priorLog=$output+'/Gradle.stdout.log'
$priorError=$output+'/Gradle.stderr.log'
if(-not [IO.File]::ReadAllText($priorLog).Contains('There is not enough space on the disk.')){throw 'Expected observed previous storage failure.'}
$priorLogSHA=(Get-FileHash -LiteralPath $priorLog).Hash.ToLowerInvariant()
$priorErrorSHA=(Get-FileHash -LiteralPath $priorError).Hash.ToLowerInvariant()
& python3.14 ($PSScriptRoot+'/Freeze-Level59GeneratedProject.py') verify $generated $frozen
if($LASTEXITCODE -ne 0){throw 'Initial frozen inputs changed before the cached retry.'}
$arguments=@('-cp',($engine+'/Tools/gradle/lib/gradle-launcher-9.3.1.jar'),'org.gradle.launcher.GradleMain','-Dorg.gradle.jvmargs=-Xmx1536m','--offline','--no-daemon','--max-workers=1','--no-configuration-cache',':launcher:assembleDebug')
$start=[DateTime]::UtcNow;$info=New-Object Diagnostics.ProcessStartInfo;$info.FileName=$engine+'/OpenJDK/bin/java.exe';$info.Arguments=$arguments -join ' ';$info.WorkingDirectory=$generated;$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true;$process=New-Object Diagnostics.Process;$process.StartInfo=$info
$stdout=[IO.FileStream]::new($output+'/GradleRetry.stdout.log',[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::ReadWrite);$stderr=[IO.FileStream]::new($output+'/GradleRetry.stderr.log',[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::ReadWrite)
try{
 if(-not $process.Start()){throw 'Standalone Gradle process did not start.'}
 $outTask=$process.StandardOutput.BaseStream.CopyToAsync($stdout);$errTask=$process.StandardError.BaseStream.CopyToAsync($stderr)
 [IO.File]::WriteAllText($output+'/PackagingRetryLaunch.json',([pscustomobject]@{pid=$process.Id;utc=$start.ToString('o');java=$info.FileName;arguments=$arguments;project=$generated;heapMiB=1536;workers=1;editorExited=$true;versionCode=23}|ConvertTo-Json -Depth 4),$utf8)
 Write-Output ('Cached standalone59 Gradle retry PID '+$process.Id+'; live logs '+$output+'/GradleRetry.stdout.log')
 $process.WaitForExit();[Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]@($outTask,$errTask));$exit=$process.ExitCode
}finally{$stdout.Dispose();$stderr.Dispose();$process.Dispose()}
if($exit -ne 0){throw ('Standalone Gradle returned '+$exit)}
if([IO.File]::ReadAllText($output+'/GradleRetry.stdout.log') -notmatch 'BUILD SUCCESSFUL'){throw 'Actual Gradle success marker missing.'}
& python3.14 ($PSScriptRoot+'/Freeze-Level59GeneratedProject.py') verify $generated $frozen;if($LASTEXITCODE -ne 0){throw 'Frozen generated input changed during packaging.'}
$built=$generated+'/launcher/build/outputs/apk/debug/launcher-debug.apk';if(-not(Test-Path -LiteralPath $built) -or (Get-Item -LiteralPath $built).LastWriteTimeUtc -lt $start){throw 'Freshly packaged APK required.'};Copy-Item -LiteralPath $built -Destination $apk
$hash=(Get-FileHash -LiteralPath $apk).Hash.ToLowerInvariant();if($hash -ne (Get-FileHash -LiteralPath $built).Hash.ToLowerInvariant()){throw 'External APK copy changed.'}
$receipt=[pscustomobject]@{status='PASS_ANDROID_QA_BUILD';error='';unity='6000.3.27f1';canonicalEngine='2022.3.62f3';package='com.hotr.chaptertwo20261123';allowedLevel=59;versionCode=23;revision='level59-turtle-art-v1';apk=$apk;sha256=$hash;bytes=(Get-Item -LiteralPath $apk).Length;errors=0;loggedErrors=0;warnings=$export.warnings;processExitCode=$exit;processExitCodeObserved=$true;packagingMethod='cached_retry_of_frozen_gradle_after_storage_recovery';priorGradleStdoutSHA256=$priorLogSHA;priorGradleStderrSHA256=$priorErrorSHA;generatedInputsSHA256=(Get-FileHash -LiteralPath $frozen).Hash.ToLowerInvariant();sourceManifestSHA256=(Get-FileHash -LiteralPath ($output+'/ProductionSourceManifest.json')).Hash.ToLowerInvariant();preflightSHA256=(Get-FileHash -LiteralPath ($output+'/ProbePreflight.json')).Hash.ToLowerInvariant();scope='Exact qualified59 exported project; no SDK/engine/paging change. APK identity, player/renderer, physical-device and owner acceptance are separate.'}
[IO.File]::WriteAllText($output+'/BuildReceipt.json',($receipt|ConvertTo-Json -Depth 4),$utf8)
& ($PSScriptRoot+'/Verify-Level59Apk.ps1') -RunLabel $RunLabel
