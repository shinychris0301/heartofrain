$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review329\Unity6'
$apk='E:\HOTR_BuildTemp\Review329\Level20Preview329.apk'
$output=Join-Path $root 'Verification\Evidence\Review329\Build'
$temp='E:\HOTR_BuildTemp\Review329\Temp'
if((Test-Path -LiteralPath $apk)){throw 'Preview APK already exists; choose a new path after a source change'}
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
if($process.ExitCode -ne 0 -or -not (Test-Path $report)){throw "Android build failed: exit $($process.ExitCode); see $log"}
$result=Get-Content $report -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $result.errors -ne 0){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) apk=$apk sha256=$($result.apkSha256)"
