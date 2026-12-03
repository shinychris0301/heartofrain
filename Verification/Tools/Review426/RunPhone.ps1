param([string]$BuildSuffix='A')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review426';$phone=Join-Path $out 'Phone';New-Item -ItemType Directory -Force $phone|Out-Null
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE';$pkg='com.heartoftherain.review426';$remote='/sdcard/Android/data/'+$pkg+'/files';$apk='E:\HOTR_BuildTemp\Review426\GoldenHeart_GameplayReview426'+$BuildSuffix+'.apk'
$build=Get-Content (Join-Path $out ('Build'+$BuildSuffix+'\BuildReceipt.json')) -Raw|ConvertFrom-Json
if($build.status -ne 'PASS_ISOLATED_REVIEW426' -or (Get-FileHash $apk).Hash.ToLowerInvariant() -ne $build.apkSha256){throw 'APK receipt/hash mismatch'}
$focus=(& $adb -s $serial shell dumpsys window | Select-String 'mCurrentFocus=' | Select-Object -First 1).Line;if($focus -notmatch '(?i)launcher|com\.heartoftherain\.review426/'){throw 'Phone is in another app; do not interrupt'}
& $adb -s $serial install -r -t $apk;if($LASTEXITCODE -ne 0){throw 'Audit APK install failed'}
& $adb -s $serial shell am force-stop $pkg
& $adb -s $serial shell rm -f ($remote+'/TutorialAudit426.json') ($remote+'/Input426.txt')
& $adb -s $serial shell am start -W -n ($pkg+'/com.unity3d.player.UnityPlayerActivity');if($LASTEXITCODE -ne 0){throw 'Audit launch failed'}
$sent=@{};$done=$false;$last='';$utf8=[Text.UTF8Encoding]::new($false)
foreach($n in 1..350){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $serial shell cat ($remote+'/TutorialAudit426.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){Start-Sleep -Seconds 2;continue};try{$r=$raw|ConvertFrom-Json}catch{Start-Sleep -Seconds 1;continue}
 [IO.File]::WriteAllText((Join-Path $phone 'DeviceChecks.json'),$raw,$utf8);$key=[string]$r.level+'_'+$r.status;if($last -ne $key){$key+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$key}
 if($r.status -like 'WAITING_*' -and !$sent.ContainsKey($key)){
  $focus=(& $adb -s $serial shell dumpsys window | Select-String 'mCurrentFocus=' | Select-Object -First 1).Line;if($focus -notmatch 'com\.heartoftherain\.review426/'){throw 'Audit lost focus; no input sent'}
  if($r.input -eq 'tap'){& $adb -s $serial shell input tap $r.fromX $r.fromY}else{& $adb -s $serial shell input swipe $r.fromX $r.fromY $r.toX $r.toY 350};if($LASTEXITCODE -ne 0){throw 'Android input dispatch failed'}
  & $adb -s $serial shell touch ($remote+'/Input426.txt');if($LASTEXITCODE -ne 0){throw 'Android input acknowledgement failed'};$sent[$key]=$true
 }
 if($r.status -eq 'COMPLETE_AUDIT_WITH_GAPS426' -or $r.status -like 'FAIL_*'){$done=$true;break};Start-Sleep -Seconds 2
}
if(!$done){throw 'Audit timeout; partial report retained'}
foreach($row in $r.levels){foreach($name in $row.captures){$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $serial pull ($remote+'/'+$name) (Join-Path $phone $name) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw ('Capture missing: '+$name)}}}
if($r.status -ne 'COMPLETE_AUDIT_WITH_GAPS426'){throw ('Audit harness failed: '+$r.error)}
if($sent.Count -ne 11 -or $r.levels.Count -ne 16 -or $r.errors -ne 0 -or $r.exceptions -ne 0){throw 'Incomplete physical audit'}
$path=((& $adb -s $serial shell pm path $pkg)-join '').Trim().Replace('package:','');if(!$path.StartsWith('/data/app/') -or !$path.EndsWith('/base.apk')){throw 'Unexpected APK path'};$hash=(((& $adb -s $serial shell sha256sum $path)-join '').Split(' ')[0]).ToLowerInvariant();if($hash -ne $build.apkSha256){throw 'Installed APK differs from qualified artifact'}
[IO.File]::WriteAllText((Join-Path $phone 'InstalledReceipt.json'),([pscustomobject]@{status='VERIFIED_AUDIT_INSTALL426';package=$pkg;sha256=$hash;androidInputs=$sent.Count;levels=$r.levels.Count;mainProfileTouched=$false;allTutorialsCorrect=$false}|ConvertTo-Json),$utf8)
'COMPLETE: physical tutorial audit finished with '+$r.gaps.Count+' reported gaps; this does not mean the tutorials pass.'
