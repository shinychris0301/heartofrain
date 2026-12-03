$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review446\Phone'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE'
$installed=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $out '..\BuildA\BuildReceipt.json') -Raw|ConvertFrom-Json
if($installed.status -ne 'PASS_MANUAL_INSTALL446' -or $installed.apkSHA256 -ne $build.apkSha256){throw 'Qualified final manual phone installation required'}
$mainBefore=(& $adb -s $serial shell pm path com.heartoftherain.game)-join ''
if(!$mainBefore.StartsWith('package:')){throw 'Preserved main app must remain installed'}
$prior=(& $adb -s $serial shell pm path com.heartoftherain.review445)-join ''
$removed=$false
if($prior.StartsWith('package:')){
 $raw=(& $adb -s $serial shell 'if [ -f /sdcard/Android/data/com.heartoftherain.review445/files/Review445_Manual.json ]; then cat /sdcard/Android/data/com.heartoftherain.review445/files/Review445_Manual.json; else cat /sdcard/Android/data/com.heartoftherain.review445/files/Review445_Device.json; fi')-join "`n"
 $report=$raw|ConvertFrom-Json
 if($report.mode -notin @('manual','auto')){throw 'Previous QA report must be archived before exact-package removal'}
 [IO.File]::WriteAllText((Join-Path $out 'Approved33Archived.json'),$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $serial uninstall com.heartoftherain.review445
 if($LASTEXITCODE -ne 0){throw 'Superseded exact QA package removal failed'}
 $removed=$true
}
$mainAfter=(& $adb -s $serial shell pm path com.heartoftherain.game)-join ''
$current=(& $adb -s $serial shell pm path com.heartoftherain.review446)-join ''
if($mainBefore -ne $mainAfter -or !$current.StartsWith('package:')){throw 'Main/current package retention mismatch'}
$result=[ordered]@{status='PASS_PHONE_QA_CLEANUP446';removedPackage=if($removed){'com.heartoftherain.review445'}else{'already absent'};retainedCurrent='com.heartoftherain.review446';retainedMain='com.heartoftherain.game';mainDataTouched=$false;mainVersionCode=337;mainVersionName='0.9.170'}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: previous phone QA33 archived/removed;current manual Level34 and main app retained.'
