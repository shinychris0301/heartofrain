param([ValidateSet('0O65604F32201CFE')][string]$Serial='0O65604F32201CFE')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review435\Phone';$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$installed=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
if($installed.status -notin @('PASS_MANUAL_INSTALL435','PASS_PRESERVED_INSTALL435') -or $installed.package -ne 'com.heartoftherain.review435'){throw 'New preview must be qualified and installed first'}
$main=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join '';$current=(& $adb -s $Serial shell pm path com.heartoftherain.review435)-join ''
if(!$main.StartsWith('package:') -or !$current.StartsWith('package:')){throw 'Both main app and new preview must remain installed'}
$priorPath=(& $adb -s $Serial shell pm path com.heartoftherain.review434)-join ''
$archive=Join-Path $root 'Verification\Evidence\GoldenHeart\Review434\Phone\OwnerApproved20261117.json'
if($priorPath.StartsWith('package:')){
 $raw=(& $adb -s $Serial shell 'if [ -f /sdcard/Android/data/com.heartoftherain.review434/files/Review434_Manual.json ]; then cat /sdcard/Android/data/com.heartoftherain.review434/files/Review434_Manual.json; else cat /sdcard/Android/data/com.heartoftherain.review434/files/Review434_Device.json; fi')-join "`n";$prior=$raw|ConvertFrom-Json
 if($prior.mode -notin @('manual','auto')){throw 'Prior report must be readable before exact-package removal'}
 [IO.File]::WriteAllText($archive,$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $Serial uninstall com.heartoftherain.review434;if($LASTEXITCODE -ne 0){throw 'Prior exact QA package removal failed'}
}
if(!(Test-Path -LiteralPath $archive)){throw 'Owner-approved prior report was not archived'}
$all=(& $adb -s $Serial shell pm list packages 'com.heartoftherain')-join "`n"
if($all -match 'package:com\.heartoftherain\.review434\b' -or $all -notmatch 'package:com\.heartoftherain\.review435\b' -or $all -notmatch 'package:com\.heartoftherain\.game\b'){throw 'QA retention mismatch'}
$result=[ordered]@{status='PASS_QA_CLEANUP435';removedPackage='com.heartoftherain.review434';priorReportArchived=$true;retainedCurrent='com.heartoftherain.review435';retainedMain='com.heartoftherain.game';mainDataTouched=$false}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: approved QA434 archived/removed; current QA435 and main game retained.'
