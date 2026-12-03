param([switch]$Execute,[ValidateSet('BeforeBuild','AfterBuild')][string]$Phase='BeforeBuild')
$ErrorActionPreference='Stop'
$taskRoot='E:\HOTR_BuildTemp\ChapterTwo20261123'
$taskProject=[IO.Path]::GetFullPath((Join-Path $taskRoot 'Game\Library\Bee\Android\Prj\IL2CPP\Gradle'))
$taskTools='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$taskOutput=Join-Path 'E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build054C/OfficialGradleClean' $Phase
if($taskProject -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Library\Bee\Android\Prj\IL2CPP\Gradle'){throw 'Unexpected generated QA Gradle project.'}
if(@(Get-Process Unity -ErrorAction SilentlyContinue).Count){throw 'Wait for the shared Unity lease before running Gradle cleanup.'}
$taskBuildTargets=@('launcher','unityLibrary')|ForEach-Object {[IO.Path]::GetFullPath((Join-Path $taskProject ($_+'\build')))}
foreach($taskTarget in $taskBuildTargets){
    if(-not $taskTarget.StartsWith($taskProject+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Generated module target escaped the isolated Gradle project.'}
    $taskAncestor=Get-Item -LiteralPath (Split-Path $taskTarget) -Force
    while($taskAncestor -and $taskAncestor.FullName.StartsWith($taskRoot,[StringComparison]::OrdinalIgnoreCase)){
        if(($taskAncestor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Reparse-point module/ancestor requires separate review.'}
        $taskAncestor=$taskAncestor.Parent
    }
}
$taskGradleSources=Get-ChildItem -LiteralPath $taskProject -Filter '*.gradle' -File -Recurse
foreach($taskGradleSource in $taskGradleSources){
    $taskText=[IO.File]::ReadAllText($taskGradleSource.FullName)
    if($taskText -match '(?m)^\s*(?:buildDir\s*=|(?:layout\.)?buildDirectory\s*(?:=|\.set))'){throw 'Custom build directory requires explicit review before official clean.'}
}
$env:JAVA_HOME=Join-Path $taskTools 'OpenJDK'
$env:ANDROID_HOME=Join-Path $taskTools 'SDK'
$env:ANDROID_USER_HOME=Join-Path $taskRoot 'AndroidUser'
$env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache'
$env:TEMP=Join-Path $taskRoot 'Temp';$env:TMP=$env:TEMP
$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
New-Item -ItemType Directory -Path $taskOutput -Force|Out-Null
$taskArguments=@('-classpath',(Join-Path $taskTools 'Tools\gradle\lib\gradle-launcher-9.3.1.jar'),
    'org.gradle.launcher.GradleMain','--project-dir',$taskProject,'--offline','--no-daemon','--no-configuration-cache',
    '-Dorg.gradle.jvmargs=-Xmx2048m',':launcher:clean',':unityLibrary:clean',
    '-x',':unityLibrary:externalNativeBuildCleanDebug','-x',':unityLibrary:externalNativeBuildCleanRelease')
if(-not $Execute){$taskArguments+='--dry-run'}
$taskBefore=(Get-PSDrive E).Free
$taskBaselineApk=Join-Path $taskRoot 'GoldenHeart_Level051_Build051F2.apk'
$taskBaselineHash=(Get-FileHash -LiteralPath $taskBaselineApk -Algorithm SHA256).Hash.ToLowerInvariant()
if($taskBaselineHash -ne '55ff41396d2593c415128ad4d849298efc9b3184e90139bdb7fe633bac3b745d'){throw 'Frozen F2 APK differs before official Gradle maintenance.'}
$taskLabel=if($Execute){'Execute'}else{'DryRun'}
$taskProcess=Start-Process -FilePath (Join-Path $env:JAVA_HOME 'bin\java.exe') -ArgumentList $taskArguments -PassThru -Wait -WindowStyle Hidden `
    -RedirectStandardOutput (Join-Path $taskOutput ($taskLabel+'.stdout.log')) -RedirectStandardError (Join-Path $taskOutput ($taskLabel+'.stderr.log'))
$taskExit=$taskProcess.ExitCode
$taskBaselineAfter=(Get-FileHash -LiteralPath $taskBaselineApk -Algorithm SHA256).Hash.ToLowerInvariant()
if($taskBaselineAfter -ne $taskBaselineHash){throw 'Frozen F2 APK changed during official Gradle maintenance.'}
Get-Content -LiteralPath (Join-Path $taskOutput ($taskLabel+'.stdout.log'))
Get-Content -LiteralPath (Join-Path $taskOutput ($taskLabel+'.stderr.log'))
$taskReceipt=[pscustomobject]@{operation='Official Gradle clean tasks';executed=[bool]$Execute;project=$taskProject;
    moduleBuildTargets=$taskBuildTargets;arguments=$taskArguments;exitCode=$taskExit;freeBefore=$taskBefore;freeAfter=(Get-PSDrive E).Free;
    gradleDependencyCachePreserved=$true;nativeBeeCachePreserved=$true;allApksPreserved=$true;sourceAssetsPreserved=$true;
    frozenF2Apk=$taskBaselineApk;frozenF2ApkSHA256Before=$taskBaselineHash;frozenF2ApkSHA256After=$taskBaselineAfter;
    noShellRecursiveDeletion=$true;utc=[DateTime]::UtcNow.ToString('o')}
[IO.File]::WriteAllText((Join-Path $taskOutput ($taskLabel+'.json')),($taskReceipt|ConvertTo-Json -Depth 5),[Text.UTF8Encoding]::new($false))
if($taskExit -ne 0){throw 'Official Gradle clean failed; preserve the error and do not substitute a deletion API.'}
