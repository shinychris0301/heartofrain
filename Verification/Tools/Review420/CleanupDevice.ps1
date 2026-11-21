$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review420\LDPlayer'
$report=Get-Content (Join-Path $out 'DeviceChecks.json') -Raw|ConvertFrom-Json
$receipt=Get-Content (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL13_DEVICE420' -or $receipt.status -ne 'PASS_MANUAL_INSTALL420'){throw 'Preserve incomplete preview'}
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='emulator-5560'
$model=(& $adb -s $serial shell getprop ro.product.model)-join ''
if($model.Trim() -ne 'V2324A'){throw 'Dedicated emulator identity mismatch'}
$removed=@();$absent=@()
foreach($pkg in @('com.heartoftherain.review418','com.heartoftherain.review419','com.heartoftherain.review420')){
 $installed=(& $adb -s $serial shell pm list packages $pkg)-join "`n"
 if($installed -split "`n" -contains ('package:'+$pkg)){
  & $adb -s $serial uninstall $pkg
  if($LASTEXITCODE -ne 0){throw ('Could not remove completed preview '+$pkg)}
  $remaining=(& $adb -s $serial shell pm list packages $pkg)-join "`n"
  if($remaining -split "`n" -contains ('package:'+$pkg)){throw ('Preview remains installed '+$pkg)}
  $removed+=$pkg
 }else{$absent+=$pkg}
}
[ordered]@{status='PASS_EMULATOR_PREVIEW_CLEANUP420';serial=$serial;model=$model.Trim();removed=$removed;alreadyAbsent=$absent;mainAppTouched=$false;physicalPhoneTouched=$false;latestApkRetainedOnE=$true}|ConvertTo-Json -Depth 3|Set-Content -LiteralPath (Join-Path $out 'CleanupReceipt.json') -Encoding UTF8
'Completed own emulator previews removed; APK and evidence retained on E:.'
