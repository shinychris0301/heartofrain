param([string]$RequestedSerial='')
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$apk='E:\HOTR_BuildTemp\Review368\Level50Preview368.apk'
$package='com.heartoftherain.integration368'
$devices=@(& $adb devices | Where-Object {$_ -match '^\S+\s+device$'} | ForEach-Object {($_ -split '\s+')[0]})
$phone=@($devices | Where-Object {$_ -notmatch '^emulator-'})
if($phone.Count -gt 1){throw 'Multiple physical phones connected; select the intended device first'}
$serial=if($RequestedSerial){
    if($devices -notcontains $RequestedSerial){throw "Requested Android device is unavailable: $RequestedSerial"}
    $RequestedSerial
}elseif($phone.Count -eq 1){$phone[0]}elseif($devices -contains 'emulator-5554'){'emulator-5554'}else{throw 'No authorized phone or LDPlayer emulator'}
$out=Join-Path $root $(if($serial -eq 'emulator-5554'){'Verification\Evidence\Review368\LDPlayer'}else{'Verification\Evidence\Review368\Phone'})
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review368\Build\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne $package -or
   $build.apkSha256 -ne (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()){throw 'Corrected APK receipt mismatch'}
New-Item -ItemType Directory -Path $out -Force|Out-Null
& $adb -s $serial install -r $apk | Out-Null
if($LASTEXITCODE -ne 0){throw 'Level 50 isolated install failed'}
& $adb -s $serial shell am start -n "$package/com.unity3d.player.UnityPlayerActivity" | Out-Null
if($LASTEXITCODE -ne 0){throw 'Level 50 isolated app launch failed'}
if($serial -ne 'emulator-5554'){
    Start-Sleep -Seconds 4
    $activity=(& $adb -s $serial shell dumpsys activity activities | Select-String 'topResumedActivity' | Select-Object -First 1).ToString()
    if($activity.Contains('com.oplus.phonemanager.securitycheck.SecurityCheckActivity')){
        & $adb -s $serial shell screencap -p /sdcard/Review368InstallSafety.png | Out-Null
        & $adb -s $serial pull /sdcard/Review368InstallSafety.png (Join-Path $out 'InstallSafety.png') | Out-Null
        & $adb -s $serial shell uiautomator dump /sdcard/Review368InstallSafety.xml | Out-Null
        $xml=& $adb -s $serial shell cat /sdcard/Review368InstallSafety.xml
        if(($xml -join '') -notmatch 'text="Safe"' -or ($xml -join '') -notmatch 'text="Open"'){
            throw 'Realme install safety screen needs a manual check; no button tapped'
        }
        & $adb -s $serial shell input tap 355 1400 | Out-Null
    }
}
$json=$null
for($i=0;$i -lt 360;$i++){
    & $adb -s $serial shell test -f "/sdcard/Android/data/$package/files/Review368_DeviceChecks.json" | Out-Null
    if($LASTEXITCODE -eq 0){
        $response=& $adb -s $serial shell cat "/sdcard/Android/data/$package/files/Review368_DeviceChecks.json"
        if($LASTEXITCODE -eq 0 -and $response){$json=$response -join "`n";break}
    }
    Start-Sleep -Seconds 3
}
if($json){[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$json+"`n",[Text.UTF8Encoding]::new($false))}
foreach($name in @('opening','terminal')){
    $remote="/sdcard/Android/data/$package/files/Review368_$name.png"
    & $adb -s $serial shell test -f $remote | Out-Null
    if($LASTEXITCODE -eq 0){& $adb -s $serial pull $remote (Join-Path $out ($name+'.png')) | Out-Null}
}
& $adb -s $serial uninstall $package | Out-Null
if(-not $json){throw 'Level 50 Android report timed out; isolated package uninstalled'}
$result=$json|ConvertFrom-Json
if($result.status -ne 'PASS_LEVEL50_ANDROID' -or $result.errors -ne 0 -or $result.exceptions -ne 0){throw "Level 50 Android check failed: $($result.error)"}
Write-Output "$($result.status) actions=$($result.acceptedActions) movesLeft=$($result.terminalMoves) vacancies=$($result.terminalVacant); test package uninstalled"
