param([Parameter(Mandatory=$true)][ValidateSet('0O65604F32201CFE','127.0.0.1:5561','emulator-5560')][string]$Serial,[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$pkg='com.heartoftherain.review455';$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review455';$apk='E:\HOTR_BuildTemp\Review455\GoldenHeart_GameplayReview455'+$BuildSuffix+'.apk'
$build=Get-Content (Join-Path $out ('Build'+$BuildSuffix+'\BuildReceipt.json')) -Raw|ConvertFrom-Json;if($build.status -ne 'PASS_ISOLATED_REVIEW455' -or (Get-FileHash $apk).Hash.ToLowerInvariant() -ne $build.apkSha256){throw 'Final APK receipt/hash mismatch'}
& $adb -s $Serial install -r -t $apk;if($LASTEXITCODE -ne 0){throw 'Isolated APK install failed'}
& $adb -s $Serial shell am force-stop $pkg
& $adb -s $Serial shell mkdir -p ('/sdcard/Android/data/'+$pkg+'/files')
& $adb -s $Serial push (Join-Path $out 'AutoMode.txt') ('/sdcard/Android/data/'+$pkg+'/files/Mode455.txt');if($LASTEXITCODE -ne 0){throw 'Auto mode could not be selected'}
& $adb -s $Serial shell rm -f ('/sdcard/Android/data/'+$pkg+'/files/Review455_Device.json')
& $adb -s $Serial shell rm -f ('/sdcard/Android/data/'+$pkg+'/files/Outside455.txt') 
& $adb -s $Serial shell am start -W -n ($pkg+'/com.unity3d.player.UnityPlayerActivity')
if($LASTEXITCODE -ne 0){throw 'Isolated QA launch failed'}
'Launched final Level 43 falling-egg QA build on '+$Serial
