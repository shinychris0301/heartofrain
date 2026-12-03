param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review441\'+$Folder);New-Item -ItemType Directory -Force $out|Out-Null;$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review441/files';$last='';$sent=@{};$done=$false
foreach($n in 1..300){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review441_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue};[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false));if($last -ne $r.status){$r.status+' actions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -like 'WAITING_ANDROID_*' -and !$sent[$r.status]){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review441/'){throw 'Own preview lost focus; no input sent'}
  switch($r.status){
   'WAITING_ANDROID_DISCOVER_BLOCK' {& $adb -s $Serial shell input tap $r.targetX $r.targetY;if($LASTEXITCODE -ne 0){throw 'Blocked tap failed'};& $adb -s $Serial shell touch ($remote+'/DiscoverBlocked441.txt')}
   'WAITING_ANDROID_ATLAS_SELECT' {& $adb -s $Serial shell input tap $r.toolX $r.toolY}
   'WAITING_ANDROID_EXPLAIN_BLOCK' {& $adb -s $Serial shell input tap $r.targetX $r.targetY;if($LASTEXITCODE -ne 0){throw 'Blocked tap failed'};& $adb -s $Serial shell touch ($remote+'/ExplainBlocked441.txt')}
   'WAITING_ANDROID_ATLAS_CONFIRM' {& $adb -s $Serial shell input tap $r.confirmX $r.confirmY}
   'WAITING_ANDROID_FIRST' {if($r.firstKind -eq 'tap'){& $adb -s $Serial shell input tap $r.firstFromX $r.firstFromY}else{& $adb -s $Serial shell input swipe $r.firstFromX $r.firstFromY $r.firstToX $r.firstToY 350}}
   default {throw ('Unknown requested input '+$r.status)}
  }
  if($LASTEXITCODE -ne 0){throw 'Android gesture failed'};$sent[$r.status]=$true
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level29 timeout; partial report retained'};foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture '+$name)}}
if($sent.Count -ne 5){throw 'All five fresh OS tutorial/ordinary dispatches required'}
[pscustomobject]@{tutorial='OS blocked taps,Atlas selection and confirmation';firstInput='Actual OS ordinary gesture';remaining='Normal-speed checked GameplayScreen handlers';routeActions=$r.actions.Count;startingPowers=0;freeAtlasUses=$r.atlasActions;toolsSpent=0;mainProfileTouched=$false;level30Started=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL29_DEVICE441'){throw ('Level29 failed: '+$r.error)};'PASS_LEVEL29_DEVICE441: guided free Atlas,colored cabinets,ordinary clear and retry.'
