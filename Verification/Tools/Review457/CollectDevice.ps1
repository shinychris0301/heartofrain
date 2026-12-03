param([ValidateSet('0O65604F32201CFE','emulator-5560','127.0.0.1:5561')][string]$Serial='emulator-5560',[ValidateSet('Phone','LDPlayer')][string]$Folder='LDPlayer')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review457\'+$Folder);New-Item -ItemType Directory -Force $out|Out-Null;$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review457/files';$last='';$sent=@{};$done=$false
foreach($n in 1..300){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review457_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue};[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false));if($last -ne $r.status){$r.status+' actions='+$r.actions+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -like 'WAITING_ANDROID_*' -and !$sent[$r.status]){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review457/'){throw 'Own preview lost focus;no input sent'}
  switch($r.status){
   'WAITING_ANDROID_OUTSIDE' {& $adb -s $Serial shell input tap $r.outsideX $r.outsideY;if($LASTEXITCODE -ne 0){throw 'Outside tap failed'};& $adb -s $Serial shell touch ($remote+'/Outside457.txt')}
   'WAITING_ANDROID_FIRST' {if($r.firstKind -eq 'tap'){& $adb -s $Serial shell input tap $r.fromX $r.fromY}else{& $adb -s $Serial shell input swipe $r.fromX $r.fromY $r.toX $r.toY 350}}
   default {throw ('Unknown requested input '+$r.status)}
  }
  if($LASTEXITCODE -ne 0){throw 'Android gesture failed'};$sent[$r.status]=$true
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level45 timeout;partial report retained'}
foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture '+$name)}}
[pscustomobject]@{firstInput='Actual OS outside-mask tap and first clean vertical swipe';remaining='Normal-speed checked GameplayScreen handlers';routeActions=$r.actions;startingPowers=0;toolsSpent=0;mainProfileTouched=$false;level46Started=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($sent.Count -ne 2){throw 'Two fresh OS input dispatches required'}
if($r.status -ne 'PASS_LEVEL45_DEVICE457'){throw ('Level45 failed: '+$r.error)}
'PASS_LEVEL45_DEVICE457: falling eggs,Guardian Seal rays,power absorption,retirement,purple floor,shell fragments,clear and retry.'
