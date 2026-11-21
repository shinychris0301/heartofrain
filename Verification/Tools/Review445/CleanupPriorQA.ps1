param([ValidateSet('emulator-5560','127.0.0.1:5561')][string]$Serial='emulator-5560')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review445\LDPlayer'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$receipt=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $out '..\BuildA\BuildReceipt.json') -Raw|ConvertFrom-Json
if($receipt.status -ne 'PASS_MANUAL_INSTALL445' -or $receipt.package -ne 'com.heartoftherain.review445' -or $receipt.apkSHA256 -ne $build.apkSha256){throw 'Qualified final manual install required'}
$current=(& $adb -s $Serial shell pm path com.heartoftherain.review445)-join ''
if(!$current.StartsWith('package:')){throw 'Current preview missing'}
$mainBefore=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
$prior=(& $adb -s $Serial shell pm path com.heartoftherain.review444)-join ''
$removed=$false
if($prior.StartsWith('package:')){
 $raw=(& $adb -s $Serial shell 'if [ -f /sdcard/Android/data/com.heartoftherain.review444/files/Review444_Manual.json ]; then cat /sdcard/Android/data/com.heartoftherain.review444/files/Review444_Manual.json; else cat /sdcard/Android/data/com.heartoftherain.review444/files/Review444_Device.json; fi')-join "`n"
 $report=$raw|ConvertFrom-Json
 if($report.mode -notin @('manual','auto')){throw 'Prior report must be readable before removal'}
 [IO.File]::WriteAllText((Join-Path $out 'Approved32Archived.json'),$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $Serial uninstall com.heartoftherain.review444
 if($LASTEXITCODE -ne 0){throw 'Prior exact QA package removal failed'}
 $removed=$true
}
$mainAfter=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
$current=(& $adb -s $Serial shell pm path com.heartoftherain.review445)-join ''
$prior=(& $adb -s $Serial shell pm path com.heartoftherain.review444)-join ''
if($mainBefore -ne $mainAfter -or !$current.StartsWith('package:') -or $prior.StartsWith('package:')){throw 'Package retention mismatch'}
$result=[ordered]@{status='PASS_QA_CLEANUP445';serial=$Serial;removedPackage=if($removed){'com.heartoftherain.review444'}else{'already absent'};priorReportArchived=$removed;retainedCurrent='com.heartoftherain.review445';mainPackageUnchanged=$true;mainDataTouched=$false;phoneConnected=$false;scope='Dedicated LDPlayer instance only. No phone cleanup attempted.'}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: current manual Level33 retained; superseded emulator QA32 removed; main app untouched.'
