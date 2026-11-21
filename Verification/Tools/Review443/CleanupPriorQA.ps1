param([ValidateSet('emulator-5560')][string]$Serial='emulator-5560')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review443\LDPlayer'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$receipt=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $out '..\BuildB\BuildReceipt.json') -Raw|ConvertFrom-Json
if($receipt.status -ne 'PASS_MANUAL_INSTALL443' -or $receipt.package -ne 'com.heartoftherain.review443' -or $receipt.apkSHA256 -ne $build.apkSha256){throw 'Qualified final manual install required'}
$current=(& $adb -s $Serial shell pm path com.heartoftherain.review443)-join ''
if(!$current.StartsWith('package:')){throw 'Current preview missing'}
$mainBefore=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
$prior=(& $adb -s $Serial shell pm path com.heartoftherain.review442)-join ''
$removed=$false
if($prior.StartsWith('package:')){
 $raw=(& $adb -s $Serial shell 'if [ -f /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Manual.json ]; then cat /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Manual.json; else cat /sdcard/Android/data/com.heartoftherain.review442/files/Review442_Device.json; fi')-join "`n"
 $report=$raw|ConvertFrom-Json
 if($report.mode -notin @('manual','auto')){throw 'Prior report must be readable before removal'}
 [IO.File]::WriteAllText((Join-Path $out 'Approved30Archived.json'),$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $Serial uninstall com.heartoftherain.review442
 if($LASTEXITCODE -ne 0){throw 'Prior exact QA package removal failed'}
 $removed=$true
}
$mainAfter=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
$current=(& $adb -s $Serial shell pm path com.heartoftherain.review443)-join ''
$prior=(& $adb -s $Serial shell pm path com.heartoftherain.review442)-join ''
if($mainBefore -ne $mainAfter -or !$current.StartsWith('package:') -or $prior.StartsWith('package:')){throw 'Package retention mismatch'}
$result=[ordered]@{status='PASS_QA_CLEANUP443';serial=$Serial;removedPackage=if($removed){'com.heartoftherain.review442'}else{'already absent'};priorReportArchived=$removed;retainedCurrent='com.heartoftherain.review443';mainPackageUnchanged=$true;mainDataTouched=$false;phoneConnected=$false;scope='Dedicated LDPlayer instance only. No phone cleanup attempted.'}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: current manual Level31 retained; superseded emulator QA30 removed; main app untouched.'
