$ErrorActionPreference='Stop';$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE';$pkg='com.heartoftherain.review413';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review413';$remote='/sdcard/Android/data/'+$pkg+'/files';$auto=Get-Content (Join-Path $out 'Phone\DeviceChecks.json') -Raw|ConvertFrom-Json;$route=(Get-Content (Join-Path $out 'CheckedRoute.json') -Raw|ConvertFrom-Json).path
function ReadManual {try{$raw=(& $adb -s $serial shell cat ($remote+'/Review413_Manual.json') 2>$null)-join "`n";if($LASTEXITCODE -eq 0){return $raw|ConvertFrom-Json}}catch{};return $null}
function Focus { $f=(& $adb -s $serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line;if($f -notmatch 'com\.heartoftherain\.review413/'){throw 'QA app lost focus; no input sent'} }
& $adb -s $serial shell am force-stop $pkg
& $adb -s $serial push (Join-Path $out 'ManualMode.txt') ($remote+'/Mode413.txt')|Out-Null
& $adb -s $serial shell monkey -p $pkg -c android.intent.category.LAUNCHER 1|Out-Null
$end=[DateTime]::UtcNow.AddSeconds(90);do{Start-Sleep -Seconds 2;$m=ReadManual}while(($null -eq $m -or $m.status -ne 'MANUAL_LEVEL7_READY') -and [DateTime]::UtcNow -lt $end)
if($null -eq $m -or $m.status -ne 'MANUAL_LEVEL7_READY'){throw 'Manual opening did not become ready'}
$size=$auto.firstToY-$auto.firstFromY;$x0=$auto.firstFromX-5*$size;$y0=$auto.firstFromY+2*$size;$i=0
foreach($a in $route){Focus;$m=ReadManual;if($m.actions.Count -ne $i){throw 'Unexpected local action; stop before another touch'}
 $ax=[int][math]::Round($x0+$size*$a.ax);$ay=[int][math]::Round($y0-$size*$a.ay)
 if($a.kind -eq 'tap'){& $adb -s $serial shell input tap $ax $ay}else{$bx=[int][math]::Round($x0+$size*$a.bx);$by=[int][math]::Round($y0-$size*$a.by);& $adb -s $serial shell input swipe $ax $ay $bx $by 350}
 Start-Sleep -Seconds 2;$m=ReadManual;if($null -eq $m -or $m.actions.Count -ne ($i+1) -or $m.error.Length -gt 0 -or $m.errors -gt 0 -or $m.exceptions -gt 0){throw ('OS action not accepted cleanly: '+($i+1))};$i++;'OS action '+$i+' accepted, '+$m.actions[-1].moves+' moves / '+$m.actions[-1].violets+' targets';Start-Sleep -Seconds 6
}
$m=ReadManual;if($m.actions[-1].violets -ne 0 -or $m.actions[-1].moves -ne 19){throw 'OS route did not clear at 19 moves'};Focus
& $adb -s $serial shell screencap -p ($remote+'/FinalOS.png');$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $serial pull ($remote+'/FinalOS.png') (Join-Path $out 'Phone\FinalOS.png') 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){throw 'Final OS screenshot missing'}
$u=[Text.UTF8Encoding]::new($false);[IO.File]::WriteAllText((Join-Path $out 'Phone\FullOSManualChecks.json'),($m|ConvertTo-Json -Depth 10),$u)
[IO.File]::WriteAllText((Join-Path $out 'Phone\FullOSRoute.json'),([pscustomobject]@{status='PASS_LEVEL7_FULL_ANDROID_TOUCH413';actions=$i;moves=19;targets=0;errors=$m.errors;exceptions=$m.exceptions;legacyBodyFrames=$m.legacyBodyFrames;scope='All eleven checked actions executed as real Android touch gestures at normal speed, in manual QA mode; no automatic retry. Main profile untouched.'}|ConvertTo-Json -Depth 4),$u)
'PASS_LEVEL7_FULL_ANDROID_TOUCH413'