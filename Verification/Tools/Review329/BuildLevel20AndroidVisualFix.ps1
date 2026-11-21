$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Runtime'
$clone='E:\HOTR_BuildTemp\Review329\Unity6'
$target=Join-Path $clone 'Assets\HeartOfTheRain\M47\Runtime'
$apk='E:\HOTR_BuildTemp\Review329\Level20VisualFix329.apk'
$output=Join-Path $root 'Verification\Evidence\Review329\BuildVisualFix'
$temp='E:\HOTR_BuildTemp\Review329\Temp'
if(Test-Path -LiteralPath $apk){throw 'Visual fix APK already exists'}
foreach($name in @('SafeCounter280.cs','GameplayHUD.cs')){
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination (Join-Path $target $name) -Force
}
New-Item -ItemType Directory -Path $output,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache'
$env:ANDROID_HOME='E:\AndroidDev\Sdk'
$env:HOTR_REVIEW329_BUILD='1'
$env:HOTR_REVIEW329_APK=$apk
$env:HOTR_REVIEW329_BUILD_OUT=$output
$unity='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
$log=Join-Path $output 'Build.log'
$arguments='-batchmode -nographics -quit -buildTarget Android -projectPath "'+$clone+'" -executeMethod HeartOfTheRain.Verification.CandidatePhoneBuild264.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
$report=Join-Path $output 'BuildReceipt.json'
if($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report)){throw "Visual fix build failed: exit $($process.ExitCode); see $log"}
$result=Get-Content -LiteralPath $report -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $result.errors -ne 0){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) apk=$apk sha256=$($result.apkSha256)"
