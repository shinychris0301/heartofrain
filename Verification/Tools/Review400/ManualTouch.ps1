param([ValidateSet('Capture','Tap','Swipe')][string]$Action='Capture',[int]$X,[int]$Y,[int]$ToX,[int]$ToY,[ValidatePattern('^Manual_[A-Za-z0-9_]+$')][string]$Name)
$ErrorActionPreference='Stop'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
function GuardFocus {
 $focus=@(& $adb -s $serial shell dumpsys window | Select-String 'mCurrentFocus') -join "`n"
 if($focus -notmatch 'com\.heartoftherain\.review400/com\.unity3d\.player\.UnityPlayerActivity'){throw 'The isolated review app does not own focus; input stopped'}
}
GuardFocus
if($Action -eq 'Tap'){& $adb -s $serial shell input tap $X $Y}
elseif($Action -eq 'Swipe'){& $adb -s $serial shell input swipe $X $Y $ToX $ToY 300}
if($LASTEXITCODE -ne 0){throw 'ADB command failed'}
if($Name){
 if($Action -ne 'Capture'){Start-Sleep -Milliseconds 3000}
 GuardFocus
 & $adb -s $serial shell screencap -p /sdcard/Review400_Manual.png
 $path=Join-Path $root ('Verification\Evidence\GoldenHeart\Review400\Phone\'+$Name+'.png')
 $previous=$ErrorActionPreference
 try{$ErrorActionPreference='Continue';& $adb -s $serial pull /sdcard/Review400_Manual.png $path 2>&1 | Out-Null;$code=$LASTEXITCODE}finally{$ErrorActionPreference=$previous}
 if($code -ne 0){throw 'Native screen capture pull failed'}
 & $adb -s $serial shell rm /sdcard/Review400_Manual.png
 Write-Output $path
}
