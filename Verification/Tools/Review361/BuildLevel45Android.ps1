param([switch]$Corrected,[switch]$Final,[switch]$Verified)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone = 'E:\HOTR_BuildTemp\Review331\Unity6'
$apk = if ($Verified) { 'E:\HOTR_BuildTemp\Review361\Level45Preview361d.apk' } elseif ($Final) { 'E:\HOTR_BuildTemp\Review361\Level45Preview361c.apk' } elseif ($Corrected) { 'E:\HOTR_BuildTemp\Review361\Level45Preview361b.apk' } else { 'E:\HOTR_BuildTemp\Review361\Level45Preview361.apk' }
$output = Join-Path $root $(if ($Verified) { 'Verification\Evidence\Review361\BuildVerified' } elseif ($Final) { 'Verification\Evidence\Review361\BuildFinal' } elseif ($Corrected) { 'Verification\Evidence\Review361\BuildCorrected' } else { 'Verification\Evidence\Review361\Build' })
$temp = 'E:\HOTR_BuildTemp\Review361\BuildTemp'
if (Test-Path -LiteralPath $apk) { throw 'Level 45 preview APK already exists' }
New-Item -ItemType Directory -Path $output,$temp -Force | Out-Null
$env:TEMP = $temp
$env:TMP = $temp
$env:GRADLE_USER_HOME = 'E:\HOTR_FontGradleCache'
$env:ANDROID_HOME = 'E:\AndroidDev\Sdk'
$env:HOTR_REVIEW361_BUILD = '1'
$env:HOTR_REVIEW361_APK = $apk
$env:HOTR_REVIEW361_BUILD_OUT = $output
$unity = 'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
$log = Join-Path $output 'Build.log'
$arguments = '-batchmode -nographics -quit -buildTarget Android -projectPath "'+$clone+'" -executeMethod HeartOfTheRain.Verification.CandidatePhoneBuild264.Run -logFile "'+$log+'"'
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
$receipt = Join-Path $output 'BuildReceipt.json'
if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $receipt)) { throw "Level 45 Android build failed: exit $($process.ExitCode); see $log" }
$result = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
if ($result.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $result.errors -ne 0) { throw "$($result.status): $($result.error)" }
Write-Output "$($result.status) apk=$apk sha256=$($result.apkSha256)"
