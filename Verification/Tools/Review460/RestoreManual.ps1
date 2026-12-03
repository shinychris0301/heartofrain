param([ValidateSet('0O65604F32201CFE','emulator-5560','127.0.0.1:5561')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone',[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review460';$adb='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe';$env:ADB_SERVER_SOCKET='tcp:127.0.0.1:5052';$pkg='com.heartoftherain.review460';$remote='/sdcard/Android/data/'+$pkg+'/files'
$r=((& $adb -s $Serial shell cat ($remote+'/Review460_Device.json'))-join "`n")|ConvertFrom-Json
$qualified=Get-Content (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json
if($r.status -ne 'PASS_LEVEL47_DEVICE460' -or $r.actions -ne $qualified.routeActions){throw 'Device no longer at completed automatic review/retry; preserve any owner input'}
$build=Get-Content (Join-Path $out ('Build'+$BuildSuffix+'\BuildReceipt.json')) -Raw|ConvertFrom-Json
$packagePath=(& $adb -s $Serial shell pm path $pkg)-join ''
$installedPath=$packagePath.Trim().Replace('package:','')
if(!$installedPath.StartsWith('/data/app/') -or !$installedPath.EndsWith('/base.apk')){throw 'Unexpected installed package path'}
$hashLine=(& $adb -s $Serial shell sha256sum $installedPath)-join '';$hash=$hashLine.Split(' ')[0].ToLowerInvariant()
if($hash -ne $build.apkSha256){throw 'Installed APK differs from final review artifact'}
$manualRaw=(& $adb -s $Serial shell ('if [ -f '+$remote+'/Review460_Manual.json ]; then cat '+$remote+'/Review460_Manual.json; fi'))-join "`n"
if($manualRaw.Trim().Length -gt 0){$existing=$manualRaw|ConvertFrom-Json;if($existing.actions -gt 0){throw 'Preserve existing manual play; explicitly review/reset that attempt first'}}
& $adb -s $Serial shell am force-stop $pkg
& $adb -s $Serial shell rm -f ($remote+'/Review460_Manual.json')
& $adb -s $Serial push (Join-Path $out 'ManualMode.txt') ($remote+'/Mode460.txt');if($LASTEXITCODE -ne 0){throw 'Manual mode not saved'}
& $adb -s $Serial shell am start -W -n ($pkg+'/com.unity3d.player.UnityPlayerActivity');if($LASTEXITCODE -ne 0){throw 'Manual launch failed'}
$ready=$false
foreach($i in 1..25){Start-Sleep -Seconds 2;$old=$ErrorActionPreference;$ErrorActionPreference='Continue';$raw=(& $adb -s $Serial shell cat ($remote+'/Review460_Manual.json') 2>$null)-join "`n";$code=$LASTEXITCODE;$ErrorActionPreference=$old;if($code -ne 0){continue};try{$r=$raw|ConvertFrom-Json}catch{continue};if($r.status -eq 'MANUAL_LEVEL47_READY'){$ready=$true;break}}
if(!$ready -or $r.mode -ne 'manual' -or $r.error -or $r.actions -ne 0){throw 'Untouched manual Level 47 opening not verified'}
$windows=& $adb -s $Serial shell dumpsys window;$focus=($windows|Select-String 'mCurrentFocus='|Select-Object -First 1).Line
if($focus -notmatch 'com\.heartoftherain\.review460/'){throw 'Another app owns screen; no screenshot captured'}
Start-Sleep -Seconds 2
& $adb -s $Serial shell screencap -p ($remote+'/ManualOpening.png')
$old=$ErrorActionPreference;$ErrorActionPreference='Continue';& $adb -s $Serial pull ($remote+'/ManualOpening.png') (Join-Path $out ($Folder+'\ManualOpening.png')) 2>&1|Out-Null;$code=$LASTEXITCODE;$ErrorActionPreference=$old
if($code -ne 0){throw 'Manual opening capture missing'}
[IO.File]::WriteAllText((Join-Path $out ($Folder+'\ManualChecks.json')),$raw,[Text.UTF8Encoding]::new($false))
$receipt=[ordered]@{status='PASS_MANUAL_INSTALL460';package=$pkg;label='Golden Heart - Level 47 Test';apkSHA256=$hash;mode='manual';level=47;acceptedActions=0;automaticInput=$false;timeout=$false;screen=$Folder+'/ManualOpening.png'}
[IO.File]::WriteAllText((Join-Path $out ($Folder+'\InstalledReceipt.json')),($receipt|ConvertTo-Json)+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
'Final APK verified on '+$Folder+' and left at untouched manual Level 47 opening.'

