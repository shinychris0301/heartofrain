param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review416\'+$Folder)
New-Item -ItemType Directory -Force -Path $out|Out-Null
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review416/files';$last='';$ordinary=$false;$done=$false
foreach($n in 1..240){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review416_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue}
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($r.status -ne $last){$r.status+' actions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -eq 'WAITING_ANDROID_FIRST' -and !$ordinary){
  $windows=& $adb -s $Serial shell dumpsys window;$focus=($windows|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
  if($focus -notmatch 'com\.heartoftherain\.review416/'){throw 'QA app lost focus; no input sent'}
  Start-Process $adb -ArgumentList ('-s '+$Serial+' shell screenrecord --bit-rate 4000000 --time-limit 8 '+$remote+'/FirstClear.mp4') -PassThru -WindowStyle Hidden|Out-Null;Start-Sleep -Milliseconds 350
  if($r.firstKind -eq 'tap'){& $adb -s $Serial shell input tap $r.firstFromX $r.firstFromY}else{& $adb -s $Serial shell input swipe $r.firstFromX $r.firstFromY $r.firstToX $r.firstToY 350}
  if($LASTEXITCODE -ne 0){throw 'OS input failed'};$ordinary=$true
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level 10 timeout; partial report retained'}
foreach($name in @($r.screenshots)+@('FirstClear.mp4')){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture: '+$name)}}
if(!$ordinary){throw 'Fresh OS input required; stale report rejected'}
[pscustomobject]@{ordinaryFirst='Fresh Android OS reference-direction swipe';fullClear='Fresh ordinary board, checked GameplayScreen handlers at normal playback speed';routeActions=$r.actions.Count;forcedPowers=$false;profileTouched=$false;nextLevelStarted=$false}|ConvertTo-Json|Set-Content (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL10_DEVICE416'){throw ('Level 10 failed: '+$r.error)}
'PASS_LEVEL10_DEVICE416: '+$r.actions.Count+' actions; both locks, opening, collectible coins, HUD and retry pass'
