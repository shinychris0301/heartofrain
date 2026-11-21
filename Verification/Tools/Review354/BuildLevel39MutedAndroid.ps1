$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M48\Runtime\AdvancedObstaclePresentationPure.cs'
$target=Join-Path $clone 'Assets\HeartOfTheRain\M48\Runtime\AdvancedObstaclePresentationPure.cs'
Copy-Item -LiteralPath $source -Destination $target -Force
$apk='E:\HOTR_BuildTemp\Review354\Level39Preview354Muted.apk'
$output=Join-Path $root 'Verification\Evidence\Review354\BuildMuted'
$temp='E:\HOTR_BuildTemp\Review354\Temp'
if(Test-Path -LiteralPath $apk){throw 'Muted preview APK already exists'}
New-Item -ItemType Directory -Path $output,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache'
$env:ANDROID_HOME='E:\AndroidDev\Sdk'
$env:HOTR_REVIEW354_BUILD='1'
$env:HOTR_REVIEW354_APK=$apk
$env:HOTR_REVIEW354_BUILD_OUT=$output
$unity='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
$log=Join-Path $output 'Build.log'
$arguments='-batchmode -nographics -quit -buildTarget Android -projectPath "'+$clone+'" -executeMethod HeartOfTheRain.Verification.CandidatePhoneBuild264.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
$receipt=Join-Path $output 'BuildReceipt.json'
if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $receipt)){throw "Muted Android build failed: exit $($process.ExitCode); see $log"}
$result=Get-Content -LiteralPath $receipt -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $result.errors -ne 0){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) apk=$apk sha256=$($result.apkSha256)"
