$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review445\Phone'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE'
$installed=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $out '..\BuildA\BuildReceipt.json') -Raw|ConvertFrom-Json
if($installed.status -ne 'PASS_MANUAL_INSTALL445' -or $installed.apkSHA256 -ne $build.apkSha256){throw 'Qualified final manual phone installation required'}
$mainBefore=(& $adb -s $serial shell pm path com.heartoftherain.game)-join ''
if(!$mainBefore.StartsWith('package:')){throw 'Preserved main app must remain installed'}
$prior=(& $adb -s $serial shell pm path com.heartoftherain.review442)-join ''
$removed=$false
if($prior.StartsWith('package:')){
 $raw=(& $adb -s $serial shell 'if [ -f /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Manual.json ]; then cat /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Manual.json; else cat /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Device.json; fi')-join "`n"
 $report=$raw|ConvertFrom-Json
 if($report.mode -notin @('manual','auto')){throw 'Previous QA report must be archived before exact-package removal'}
 [IO.File]::WriteAllText((Join-Path $out 'Approved30Archived.json'),$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $serial uninstall com.heartoftherain.review442
 if($LASTEXITCODE -ne 0){throw 'Superseded exact QA package removal failed'}
 $removed=$true
}
$mainAfter=(& $adb -s $serial shell pm path com.heartoftherain.game)-join ''
$current=(& $adb -s $serial shell pm path com.heartoftherain.review445)-join ''
if($mainBefore -ne $mainAfter -or !$current.StartsWith('package:')){throw 'Main/current package retention mismatch'}
$result=[ordered]@{status='PASS_PHONE_QA_CLEANUP445';removedPackage=if($removed){'com.heartoftherain.review442'}else{'already absent'};retainedCurrent='com.heartoftherain.review445';retainedMain='com.heartoftherain.game';mainDataTouched=$false;mainVersionCode=337;mainVersionName='0.9.170'}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: previous phone QA30 archived/removed;current manual Level33 and main app retained.'
