param([string]$Serial='emulator-5560',[ValidateSet('Phone','LDPlayer')][string]$Folder='LDPlayer')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review411\'+$Folder)
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review411/files';New-Item -ItemType Directory -Force -Path $out|Out-Null
$done=$false;$sent=$false;$tapSent=$false;$last=''
foreach($n in 1..180){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review411_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){Start-Sleep -Seconds 2;continue}
 $r=$raw|ConvertFrom-Json;[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($r.status -ne $last){$r.status+' clearActions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -eq 'WAITING_ANDROID_SWIPE' -and !$sent){$focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review411/'){throw 'Dedicated QA app lost focus; no input sent'};& $adb -s $Serial shell input swipe $r.firstFromX $r.firstFromY $r.firstToX $r.firstToY 350;if($LASTEXITCODE -ne 0){throw 'Reference OS swipe failed'};$sent=$true}
 if($r.status -eq 'WAITING_ANDROID_ROCKET_TAP' -and !$tapSent){$focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review411/'){throw 'QA app lost focus before rocket tap'};& $adb -s $Serial shell input tap $r.rocketTapX $r.rocketTapY;if($LASTEXITCODE -ne 0){throw 'Rocket OS tap failed'};$tapSent=$true}
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Level 6 bounded review timeout; partial report retained'}
foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Screenshot missing: '+$name)}}
[pscustomobject]@{referenceFirst='One Android OS swipe';fullClear='Checked GameplayScreen handlers, fresh board after explicit reset';clearActions=$r.actions.Count;normalSpeed=$true;profileTouched=$false;otherLevelsStarted=0}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL6_DEVICE411'){throw ('Level 6 runtime check failed: '+$r.error)}
'PASS_LEVEL6_DEVICE411: reference first gesture and '+$r.actions.Count+'-action full clear, no managed errors/exceptions'
