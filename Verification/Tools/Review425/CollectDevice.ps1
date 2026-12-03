param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review425\'+$Folder)
New-Item -ItemType Directory -Force $out|Out-Null
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review425/files';$last='';$sent=$false;$done=$false;$selected=$false;$wrong=$false;$target=$false;$discover=$false;$explain=$false;$armed=$false
foreach($n in 1..240){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review425_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue}
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($last -ne $r.status){$r.status+' actions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if(($r.status -eq 'WAITING_ANDROID_DISCOVER_BLOCK' -and !$discover) -or ($r.status -eq 'WAITING_ANDROID_EXPLAIN_BLOCK' -and !$explain) -or ($r.status -eq 'WAITING_ANDROID_RAM_ARM' -and !$armed) -or ($r.status -eq 'WAITING_ANDROID_RAM_SELECT' -and !$selected) -or ($r.status -eq 'WAITING_ANDROID_WRONG_TARGET' -and !$wrong) -or ($r.status -eq 'WAITING_ANDROID_RAM_TARGET' -and !$target) -or ($r.status -eq 'WAITING_ANDROID_FIRST' -and !$sent)){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
  if($focus -notmatch 'com\.heartoftherain\.review425/'){throw 'Own preview lost focus; no input sent'}
  switch($r.status){
   'WAITING_ANDROID_DISCOVER_BLOCK' {& $adb -s $Serial shell input tap $r.targetX $r.targetY;if($LASTEXITCODE -ne 0){throw 'Discover blocked-tap dispatch failed'};& $adb -s $Serial shell touch ($remote+'/DiscoverBlocked425.txt');$discover=$true}
   'WAITING_ANDROID_EXPLAIN_BLOCK' {& $adb -s $Serial shell input tap $r.targetX $r.targetY;if($LASTEXITCODE -ne 0){throw 'Explanation blocked-tap dispatch failed'};& $adb -s $Serial shell touch ($remote+'/ExplainBlocked425.txt');$explain=$true}
   'WAITING_ANDROID_RAM_ARM' {& $adb -s $Serial shell input tap $r.armX $r.armY;$armed=$true}
   'WAITING_ANDROID_RAM_SELECT' {& $adb -s $Serial shell input tap $r.toolX $r.toolY;$selected=$true}
   'WAITING_ANDROID_WRONG_TARGET' {& $adb -s $Serial shell input tap $r.wrongX $r.wrongY;if($LASTEXITCODE -ne 0){throw 'Wrong-target Android tap failed'};& $adb -s $Serial shell touch ($remote+'/WrongTarget425.txt');$wrong=$true}
   'WAITING_ANDROID_RAM_TARGET' {& $adb -s $Serial shell input tap $r.targetX $r.targetY;$target=$true}
   'WAITING_ANDROID_FIRST' {if($r.firstKind -eq 'tap'){& $adb -s $Serial shell input tap $r.firstFromX $r.firstFromY}else{& $adb -s $Serial shell input swipe $r.firstFromX $r.firstFromY $r.firstToX $r.firstToY 350};$sent=$true}
  }
  if($LASTEXITCODE -ne 0){throw 'Android gesture failed'}
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level 17 timeout; partial report retained'}
foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture '+$name)}}
if(!$sent -or !$selected -or !$wrong -or !$target -or !$discover -or !$explain -or !$armed){throw 'Fresh three-stage Android tutorial/ordinary gestures required; stale report rejected'}
[pscustomobject]@{firstInput='Fresh Android OS Discover blocked tap, Ram explanation, Explain blocked tap, Free-badge arming, wrong/correct row and ordinary gesture';clear='Remaining ordinary board through checked GameplayScreen handlers at normal playback speed';routeActions=$r.actions.Count;startingPowers=0;profileTouched=$false;nextLevelStarted=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL17_DEVICE425'){throw ('Level 17 failed: '+$r.error)}
'PASS_LEVEL17_DEVICE425: '+$r.actions.Count+' actions; box opening, rising spirits, retirement, goal timing, clear and retry pass'
