param([ValidateSet('Build063A','Build063B')][string]$RunLabel='Build063A')
$ErrorActionPreference='Stop'
$root='E:/Projects/Heart_of_the_Rain'
$output=$root+'/Verification/Campaign/Chapter2Draft/Level063DeviceReview/Android/'+$RunLabel
$apk='E:/HOTR_BuildTemp/ChapterTwo20261123/GoldenHeart_Level063_'+$RunLabel+'.apk'
$versionCode=if($RunLabel -eq 'Build063A'){31}else{32}
$versionName=if($RunLabel -eq 'Build063A'){'0.9.176-level63a-mono-qa'}else{'0.9.176-level63b-mono-qa'}
$tools='E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer'
$receipt=Get-Content -LiteralPath ($output+'/BuildReceipt.json') -Encoding UTF8 -Raw|ConvertFrom-Json
if($receipt.status -ne 'PASS_ANDROID_QA_BUILD' -or $receipt.allowedLevel -ne 63 -or $receipt.versionCode -ne $versionCode -or $receipt.scriptingBackend -ne 'Mono' -or $receipt.architecture -ne 'armeabi-v7a' -or $receipt.errors -ne 0 -or $receipt.loggedErrors -ne 0){throw 'Build receipt is not a passing isolated Level 63 APK.'}
$restore=Get-Content -LiteralPath ($output+'/Restoration.json') -Encoding UTF8 -Raw|ConvertFrom-Json
if(-not $restore.androidToolPreferencesRestored -or -not $restore.cloneProductionGuardsRestored -or $restore.canonicalProjectMutated){throw 'Engine wrapper restoration must complete before APK acceptance.'}
if($RunLabel -eq 'Build063B' -and (-not $restore.generatedInputsRestored -or -not $restore.aMutableOutputMetadataRestored)){throw 'A generated input restoration is required before accepting B.'}
$hash=(Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne $receipt.sha256){throw 'Actual APK SHA does not match the completed build receipt.'}
$env:TEMP='E:/HOTR_BuildTemp/ChapterTwo20261123/Temp';$env:TMP=$env:TEMP
$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\HOTR_BuildTemp\ChapterTwo20261123\Temp -Duser.home=E:\HOTR_BuildTemp\ChapterTwo20261123\AndroidUser'
$badging=@(& ($tools+'/SDK/build-tools/36.0.0/aapt.exe') dump badging $apk)
if($LASTEXITCODE -ne 0){throw 'APK badging failed.'}
$text=$badging -join "`n"
foreach($pattern in @("package: name='com.hotr.chaptertwo20261123' versionCode='$versionCode'", "sdkVersion:'26'", "targetSdkVersion:'36'", "native-code: 'armeabi-v7a'")){if(-not $text.Contains($pattern)){throw ('APK identity mismatch: '+$pattern)}}
if(-not $text.Contains("versionName='$versionName'")){throw 'QA build revision differs from APK versionName.'}
$activity=[regex]::Match($text,"launchable-activity: name='([^']+)'").Groups[1].Value
if(-not $activity){throw 'Packaged launcher activity is missing.'}
$process=Start-Process -FilePath ($tools+'/OpenJDK/bin/java.exe') -ArgumentList @('-jar',($tools+'/SDK/build-tools/36.0.0/lib/apksigner.jar'),'verify','--verbose','--print-certs',$apk) -Wait -PassThru -WindowStyle Hidden -RedirectStandardOutput ($output+'/ApkSignature.txt') -RedirectStandardError ($output+'/ApkSignature.stderr.txt')
if($process.ExitCode -ne 0){throw 'APK signature verification failed.'}
$signature=[IO.File]::ReadAllText($output+'/ApkSignature.txt')
$certificate='091377c0bdaf547090ece389d177c56f89351d9930ca93c83aa160e843d4a495'
if($signature -notmatch 'Verified using v2 scheme .*: true' -or -not $signature.Contains($certificate)){throw 'APK must retain the qualified QA V2 certificate.'}
[IO.File]::WriteAllText($output+'/ApkBadging.txt',$text,[Text.UTF8Encoding]::new($false))
$result=[pscustomobject]@{status='PASS_LEVEL63_APK_IDENTITY';scope='Signed Level 63 emulator QA package identity.';apk=$apk;sha256=$hash;bytes=(Get-Item -LiteralPath $apk).Length;package='com.hotr.chaptertwo20261123';versionCode=$versionCode;versionName=$versionName;minSdk=26;targetSdk=36;architecture='armeabi-v7a';scriptingBackend=$receipt.scriptingBackend;launcher=$activity;certificateSHA256=$certificate;signatureV2=$true;canonicalEngine='2022.3.62f3';projectionEngine=$receipt.unity;sourceManifestSHA256=(Get-FileHash -LiteralPath ($output+'/ProductionSourceManifest.json') -Algorithm SHA256).Hash.ToLowerInvariant()}
[IO.File]::WriteAllText($output+'/ApkIdentity.json',($result|ConvertTo-Json -Depth 4),[Text.UTF8Encoding]::new($false))
$result|ConvertTo-Json
