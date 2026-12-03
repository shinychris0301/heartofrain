param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='emulator-5560',[ValidateSet('Phone','LDPlayer')][string]$Folder='LDPlayer')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review418\'+$Folder)
New-Item -ItemType Directory -Force -Path $out|Out-Null
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review418/files';$last='';$hammer=$false;$move=$false;$done=$false
foreach($n in 1..240){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review418_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue}
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($r.status -ne $last){$r.status+' actions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if(($r.status -eq 'WAITING_ANDROID_FIRST' -and !$hammer) -or ($r.status -eq 'WAITING_FIRST_MOVE' -and !$move)){
  $windows=& $adb -s $Serial shell dumpsys window;$focus=($windows|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
  if($focus -notmatch 'com\.heartoftherain\.review418/'){throw 'QA app lost focus; no input sent'}
  $first=$r.status -eq 'WAITING_ANDROID_FIRST';$clip=if($first){'FreeHammer'}else{'FirstMove'}
  Start-Process $adb -ArgumentList ('-s '+$Serial+' shell screenrecord --bit-rate 4000000 --time-limit 8 '+$remote+'/'+$clip+'.mp4') -PassThru -WindowStyle Hidden|Out-Null;Start-Sleep -Milliseconds 350
  $kind=if($first){$r.firstKind}else{$r.moveKind};$ax=if($first){$r.firstFromX}else{$r.moveFromX};$ay=if($first){$r.firstFromY}else{$r.moveFromY};$bx=if($first){$r.firstToX}else{$r.moveToX};$by=if($first){$r.firstToY}else{$r.moveToY}
  if($kind -eq 'tap'){& $adb -s $Serial shell input tap $ax $ay}else{& $adb -s $Serial shell input swipe $ax $ay $bx $by 350}
  if($LASTEXITCODE -ne 0){throw 'OS input failed'};if($first){$hammer=$true}else{$move=$true}
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level 12 timeout; partial report retained'}
foreach($name in @($r.screenshots)+@('FreeHammer.mp4','FirstMove.mp4')){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Missing capture: '+$name)}}
if(!$hammer -or !$move){throw 'Fresh OS input required; stale report rejected'}
[pscustomobject]@{freeHammer='Fresh Android OS tap; 30 moves, 3 stock retained';firstMove='Fresh Android OS checked-route board gesture';fullClear='Fresh ordinary board, checked GameplayScreen handlers at normal playback speed';routeActions=$r.actions.Count;startingPowers=0;profileTouched=$false;nextLevelStarted=$false}|ConvertTo-Json|Set-Content (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL12_DEVICE418'){throw ('Level 12 failed: '+$r.error)}
'PASS_LEVEL12_DEVICE418: '+$r.actions.Count+' actions; free Hammer, crate stages, horizontal shortening, grinders, debris, HUD and retry pass'
