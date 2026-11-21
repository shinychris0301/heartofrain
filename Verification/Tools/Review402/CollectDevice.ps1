param([string]$Serial='emulator-5560',[ValidateSet('LDPlayer','Phone')][string]$Folder='LDPlayer')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review402\'+$Folder)
$remote='/sdcard/Android/data/com.heartoftherain.review402/files'
New-Item -ItemType Directory -Force -Path $out|Out-Null
$last='';$done=$false
foreach($attempt in 1..200){
 $raw=(& $adb -s $Serial shell cat ($remote+'/Review402_Device.json') 2>$null) -join "`n"
 if($LASTEXITCODE -ne 0){Start-Sleep -Seconds 3;continue}
 $report=$raw|ConvertFrom-Json
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 $key=$report.status+':'+$report.levels[-1].level
 if($key -ne $last){Write-Output ($key+' completed='+@($report.levels|Where-Object status -ne OPEN).Count+' errors='+$report.errors+' exceptions='+$report.exceptions);$last=$key}
 if($report.status -ne 'RUNNING'){$done=$true;break}
 Start-Sleep -Seconds 3
}
if(!$done){throw 'Bounded Android review timeout; partial report retained'}
foreach($name in @($report.levels|ForEach-Object {$_.screenshots} | Select-Object -Unique)){
 $previous=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null
 $result=$LASTEXITCODE;$ErrorActionPreference=$previous
 if($result -ne 0){throw ('Missing native image '+$name)}
}
$focus=(& $adb -s $Serial shell dumpsys window | Select-String 'mCurrentFocus=' | Select-Object -First 1).Line
if($focus -match 'com.heartoftherain.review402/'){
 & $adb -s $Serial shell screencap -p /sdcard/Review402_OS.png
 $previous=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & $adb -s $Serial pull /sdcard/Review402_OS.png (Join-Path $out 'OS_Final.png') 2>&1|Out-Null
 $ErrorActionPreference=$previous
}
if($report.status -ne 'PASS_FOUR_TILES_DEVICE402'){throw 'Native obstacle review has a failure; inspect retained report'}
Write-Output ('PASS: '+$report.levels.Count+' native samples, zero in-app errors/exceptions')
