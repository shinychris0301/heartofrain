param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review442\'+$Folder);New-Item -ItemType Directory -Force $out|Out-Null;$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review442/files';$last='';$sent=@{};$done=$false
foreach($n in 1..300){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review442_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue};[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false));if($last -ne $r.status){$r.status+' actions='+$r.actions+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -like 'WAITING_ANDROID_*' -and !$sent[$r.status]){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review442/'){throw 'Own preview lost focus; no input sent'}
  switch -Regex ($r.status){
   '^WAITING_ANDROID_BLOCK([01])$' {$index=$Matches[1];& $adb -s $Serial shell input tap $r.blockedX $r.blockedY;if($LASTEXITCODE -ne 0){throw 'Blocked tap failed'};& $adb -s $Serial shell touch ($remote+'/Blocked'+$index+'442.txt')}
   '^WAITING_ANDROID_SWIPE([01])$' {& $adb -s $Serial shell input swipe $r.fromX $r.fromY $r.toX $r.toY 350}
   default {throw ('Unknown requested input '+$r.status)}
  }
  if($LASTEXITCODE -ne 0){throw 'Android gesture failed'};$sent[$r.status]=$true
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level30 timeout; partial report retained'}
foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture '+$name)}}
[pscustomobject]@{tutorial='Actual OS blocked taps and two guided swipes';remaining='Normal-speed checked GameplayScreen handlers';routeActions=$r.actions;startingPowers=0;toolsSpent=0;mainProfileTouched=$false;level31Started=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($sent.Count -ne 4){throw 'Four fresh OS tutorial dispatches required'}
if($r.status -ne 'PASS_LEVEL30_DEVICE442'){throw ('Level30 failed: '+$r.error)}
'PASS_LEVEL30_DEVICE442: Guardian stages,thread,interception,cabinets,clear and retry.'
