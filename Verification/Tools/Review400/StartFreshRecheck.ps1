$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='emulator-5560'
$package='com.heartoftherain.review400fresh'
$report='/sdcard/Android/data/'+$package+'/files/Review400_Device.json'
$receipt=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review400\BuildF\BuildReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
$apk='E:\HOTR_BuildTemp\Review400\GoldenHeart_GameplayReview400F.apk'
if($receipt.status -ne 'PASS_ISOLATED_REVIEW400' -or $receipt.package -ne $package -or (Get-FileHash -LiteralPath $apk).Hash.ToLowerInvariant() -ne $receipt.apkSha256){throw 'Verified fresh-namespace F build required'}
& $adb -s $serial install -r $apk
if($LASTEXITCODE -ne 0){throw 'Fresh isolated install failed'}
& $adb -s $serial shell am start -n ($package+'/com.unity3d.player.UnityPlayerActivity')
# Let Unity/Android create the external directory with this app UID.
# Creating it through the shell before first launch can leave stale ownership.
$present=$false
foreach($n in 1..35){
 & $adb -s $serial shell test -f $report
 if($LASTEXITCODE -eq 0){$present=$true;break}
 Start-Sleep -Milliseconds 1000
}
if(!$present){throw 'Fresh app did not produce its startup report'}
& $adb -s $serial shell am force-stop $package
& $adb -s $serial push (Join-Path $root 'Verification\Evidence\GoldenHeart\Review400\RangeCommand.json') ('/sdcard/Android/data/'+$package+'/files/Review400_Command.json')
if($LASTEXITCODE -ne 0){throw 'Range command transfer failed'}
& $adb -s $serial shell am start -n ($package+'/com.unity3d.player.UnityPlayerActivity')
'Fresh isolated 3-to-4 transition recheck started; no Android permission settings changed.'
