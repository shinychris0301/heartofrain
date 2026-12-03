param([string]$Serial='0O65604F32201CFE')
$ErrorActionPreference='Stop'
if($Serial -ne '0O65604F32201CFE'){throw 'Physical review phone only'}
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review422\Phone'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$pkg='com.heartoftherain.review422';$remote='/sdcard/Android/data/'+$pkg+'/files'
$auto=Get-Content (Join-Path $out 'DeviceChecks.json') -Raw|ConvertFrom-Json
if($auto.status -ne 'PASS_LEVEL15_DEVICE422'){throw 'Automatic qualification must pass first'}
$route=(Get-Content (Join-Path $root 'Verification\Evidence\GoldenHeart\Review422\CheckedRoute.json') -Raw|ConvertFrom-Json).path
function Read-Manual { $raw=(& $adb -s $Serial shell cat ($remote+'/Review422_Manual.json'))-join "`n";if($LASTEXITCODE -ne 0){throw 'Manual report unavailable'};return ($raw|ConvertFrom-Json) }
$r=Read-Manual
if($r.status -ne 'MANUAL_LEVEL15_READY' -or $r.actions.Count -ne 0 -or $r.mode -ne 'manual'){throw 'Untouched manual opening required'}
$cell=$auto.firstToX-$auto.firstFromX
if($cell -le 0){throw 'Invalid physical grid mapping'}
foreach($i in 0..($route.Count-1)){
 $r=Read-Manual;if($r.error -or $r.actions.Count -ne $i){throw 'Unexpected owner input or runtime fault; no further touch sent'}
 $focus=(& $adb -s $Serial shell dumpsys window|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
 if($focus -notmatch 'com\.heartoftherain\.review422/'){throw 'Other app owns foreground; no touch sent'}
 $m=$route[$i];$x=$auto.firstFromX+($m.ax-4)*$cell;$y=$auto.firstFromY+(10-$m.ay)*$cell
 if($m.kind -eq 'tap'){& $adb -s $Serial shell input tap $x $y}else{$tx=$auto.firstFromX+($m.bx-4)*$cell;$ty=$auto.firstFromY+(10-$m.by)*$cell;& $adb -s $Serial shell input swipe $x $y $tx $ty 350}
 if($LASTEXITCODE -ne 0){throw 'Android touch failed'}
 $accepted=$false;foreach($attempt in 1..12){Start-Sleep -Milliseconds 500;$r=Read-Manual;if($r.actions.Count -eq $i+1){$accepted=$true;break};if($r.error -or $r.actions.Count -gt $i+1){throw 'Touch or runtime fault'}}
 if(!$accepted){throw 'Android touch not accepted; preserve current attempt'}
 'Android manual touch '+($i+1)+' accepted; moves='+$r.actions[-1].moves
 # No Unity screenshot requests or report writes during playback. Let the
 # checked ordinary chain finish before sending its next gesture.
 Start-Sleep -Seconds 12
}
$r=Read-Manual;$last=$r.actions[-1]
$raw=$r|ConvertTo-Json -Depth 8;[IO.File]::WriteAllText((Join-Path $out 'ManualTouchReport.json'),$raw,[Text.UTF8Encoding]::new($false))
if($r.actions.Count -ne 10 -or $last.moves -ne 25 -or $last.crystals -ne 0 -or $last.coins -ne 0 -or $last.crates -ne 0 -or $last.floor -ne 0 -or $r.errors -ne 0 -or $r.exceptions -ne 0 -or $r.openingFrames -lt 20 -or $r.forbiddenDraws -ne 0 -or $r.legacyFrames -ne 0 -or $r.hudMismatchFrames -ne 0 -or $r.lockMismatchFrames -ne 0 -or $r.markerBoundsViolations -ne 0 -or $r.meshMismatchFrames -ne 0){throw 'Manual touch clear, rendering or capture-free door playback failed'}
& $adb -s $Serial shell screencap -p ($remote+'/ManualTouchFinal.png')
& $adb -s $Serial pull ($remote+'/ManualTouchFinal.png') (Join-Path $out 'ManualTouchFinal.png')
if($LASTEXITCODE -ne 0){throw 'Final touch screen missing'}
[pscustomobject]@{status='PASS_MANUAL_TOUCH422';actions=$r.actions.Count;movesLeft=$last.moves;doorFrames=$r.openingFrames;errors=$r.errors;exceptions=$r.exceptions;automaticGameInput=$false;capturesDuringAnimation=$false;productionProfileTouched=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'ManualTouchChecks.json') -Encoding UTF8
'PASS_MANUAL_TOUCH422: ten ordinary Android gestures, all objectives zero and '+$r.openingFrames+' capture-free door frames'
