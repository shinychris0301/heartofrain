$ErrorActionPreference = 'Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$apk='E:\HOTR_BuildTemp\Review361\Level45Preview361d.apk'
$package='com.heartoftherain.integration361'
$device=@()
for($attempt=0;$attempt -lt 10;$attempt++){
    $device=@(& $adb devices | Where-Object {$_ -match '^\S+\s+device$'} | ForEach-Object {($_ -split '\s+')[0]})
    if($device.Count -gt 0){break}
    Start-Sleep -Seconds 2
}
$phone=@($device | Where-Object {$_ -notmatch '^emulator-'})
if($phone.Count -gt 1){throw 'Multiple physical phones connected; select the intended device first'}
$serial=if($phone.Count -eq 1){$phone[0]}elseif($device -contains 'emulator-5554'){'emulator-5554'}else{throw 'No authorized phone or LDPlayer emulator'}
$out=Join-Path $root $(if($serial -eq 'emulator-5554'){'Verification\Evidence\Review361\LDPlayer'}else{'Verification\Evidence\Review361\Phone'})
$build=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review361\BuildVerified\BuildReceipt.json') -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or $build.package -ne $package -or
   $build.apkSha256 -ne (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'Corrected APK receipt mismatch' }
New-Item -ItemType Directory -Path $out -Force|Out-Null
& $adb -s $serial install -r $apk | Out-Null
if($LASTEXITCODE -ne 0){throw 'Level 45 isolated install failed'}
& $adb -s $serial shell am start -n "$package/com.unity3d.player.UnityPlayerActivity" | Out-Null
if($LASTEXITCODE -ne 0){throw 'Level 45 isolated app launch failed'}
$json=$null
for($i=0;$i -lt 90;$i++){
    & $adb -s $serial shell test -f "/sdcard/Android/data/$package/files/Review361_DeviceChecks.json" | Out-Null
    if($LASTEXITCODE -eq 0){
        $response=& $adb -s $serial shell cat "/sdcard/Android/data/$package/files/Review361_DeviceChecks.json"
        if($LASTEXITCODE -eq 0 -and $response){$json=$response -join "`n";break}
    }
    Start-Sleep -Seconds 3
}
if($json){[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$json+"`n",[Text.UTF8Encoding]::new($false))}
foreach($name in @('opening','first_clear','terminal')){
    $remote="/sdcard/Android/data/$package/files/Review361_$name.png"
    & $adb -s $serial shell test -f $remote | Out-Null
    if($LASTEXITCODE -eq 0){
        & $adb -s $serial pull $remote (Join-Path $out ($name+'.png')) | Out-Null
    }
}
& $adb -s $serial uninstall $package | Out-Null
if(-not $json){throw 'Level 45 Android report timed out; isolated package uninstalled'}
$result=$json|ConvertFrom-Json
if($result.status -ne 'PASS_LEVEL45_ANDROID' -or $result.errors -ne 0 -or $result.exceptions -ne 0){throw "Level 45 Android check failed: $($result.error)"}
Write-Output "$($result.status) actions=$($result.acceptedActions) movesLeft=$($result.terminalMoves) vacancies=$($result.terminalVacant); test package uninstalled"
