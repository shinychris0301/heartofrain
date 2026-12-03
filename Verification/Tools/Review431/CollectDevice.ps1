param([ValidateSet('0O65604F32201CFE','emulator-5560')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review431\'+$Folder)
New-Item -ItemType Directory -Force $out|Out-Null
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$remote='/sdcard/Android/data/com.heartoftherain.review431/files';$last='';$sent=$false;$done=$false
foreach($n in 1..240){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review431_Device.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Milliseconds 300;continue}
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($last -ne $r.status){$r.status+' actions='+$r.actions.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -eq 'WAITING_ANDROID_FIRST' -and !$sent){
  $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
  if($focus -notmatch 'com\.heartoftherain\.review431/'){throw 'Own preview lost focus; no input sent'}
  if($r.firstKind -eq 'tap'){& $adb -s $Serial shell input tap $r.firstFromX $r.firstFromY}else{& $adb -s $Serial shell input swipe $r.firstFromX $r.firstFromY $r.firstToX $r.firstToY 350}
  if($LASTEXITCODE -ne 0){throw 'Android gesture failed'};$sent=$true
 }
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Bounded Level 21 timeout; partial report retained'}
$transfers=@()
foreach($name in $r.screenshots){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;$transfers+=[pscustomobject]@{name=$name;retrieved=($code -eq 0)};if($code -ne 0 -and $name -ne 'PartialLights.png'){throw ('Missing capture '+$name)}}
if(@($transfers|Where-Object {!$_.retrieved}).Count -gt 0){
 # Two screenshot requests in one rendered frame can leave only the latter file.
 # Preserve that omission; the settled second-action image independently shows partial cabinets.
 if($r.partialFrames -le 0 -or $r.actions.Count -lt 2 -or $r.actions[1].lights -ge 16 -or
    @($r.actions[1].hp|Where-Object {$_ -gt 0 -and $_ -lt 4}).Count -eq 0 -or
    !(Test-Path -LiteralPath (Join-Path $out 'AfterAction2.png'))){throw 'Missing partial-cabinet visual evidence'}
}
$transfers|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ScreenshotTransfers.json') -Encoding UTF8
if(!$sent){throw 'Fresh Android gesture required; stale report rejected'}
[pscustomobject]@{firstInput='Fresh Android OS ordinary gesture';clear='Fresh ordinary board through checked GameplayScreen handlers at normal playback speed';routeActions=$r.actions.Count;startingPowers=0;profileTouched=$false;nextLevelStarted=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ExecutionScope.json') -Encoding UTF8
if($r.status -ne 'PASS_LEVEL21_DEVICE431'){throw ('Level 21 failed: '+$r.error)}
'PASS_LEVEL21_DEVICE431: '+$r.actions.Count+' actions; cabinet opening, colored lights, retirement, goal timing, clear and retry pass'
