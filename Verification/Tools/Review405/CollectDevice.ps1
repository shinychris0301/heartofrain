param([string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review405\'+$Folder)
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$package='com.heartoftherain.review405'
$remote='/sdcard/Android/data/'+$package+'/files'
New-Item -ItemType Directory -Force -Path $out|Out-Null
$sent=$false;$done=$false;$last=''
foreach($attempt in 1..160){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue'
 $raw=(& $adb -s $Serial shell cat ($remote+'/Review405_Device.json') 2>$null) -join "`n"
 $readExit=$LASTEXITCODE;$ErrorActionPreference=$old
 if($readExit -ne 0){Start-Sleep -Seconds 2;continue}
 $report=$raw|ConvertFrom-Json
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($report.status -ne $last){Write-Output ($report.status+' actions='+$report.actions.Count+' errors='+$report.errors+' exceptions='+$report.exceptions);$last=$report.status}
 if($report.status -eq 'WAITING_ANDROID_SWIPE' -and !$sent){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
  if($focus -notmatch 'com\.heartoftherain\.review405/'){throw 'Phone left the dedicated test app; no touch sent'}
  & $adb -s $Serial shell input swipe $report.firstFromX $report.firstFromY $report.firstToX $report.firstToY 350
  if($LASTEXITCODE -ne 0){throw 'Android swipe transport failed'}
  $sent=$true
 }
 if($report.status -like 'PASS_*' -or $report.status -like 'FAIL_*'){$done=$true;break}
 Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level 3 device timeout; partial report retained'}
foreach($name in $report.screenshots){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null
 $exit=$LASTEXITCODE;$ErrorActionPreference=$old
 if($exit -ne 0){throw ('Missing screenshot '+$name)}
}
$processId=((& $adb -s $Serial shell pidof $package)-join '').Trim()
if($processId -match '^\d+$'){& $adb -s $Serial logcat -d --pid=$processId -t 600|Set-Content -LiteralPath (Join-Path $out 'GameProcess.log') -Encoding UTF8}
[pscustomobject]@{firstAction=$sent;method='Android input swipe';remainingActions='GameplayScreen private input methods, normal playback speed';level=3;otherLevelsStarted=0;mainPackageTouched=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($report.status -ne 'PASS_LEVEL3_DEVICE405'){throw ('Phone check failed: '+$report.error)}
'PASS_LEVEL3_DEVICE405: '+$report.actions.Count+' actions, '+$report.frames+' sampled frames, no managed errors/exceptions'
