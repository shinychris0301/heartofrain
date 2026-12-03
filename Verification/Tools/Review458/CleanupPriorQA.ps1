param([ValidateSet('0O65604F32201CFE','emulator-5560','127.0.0.1:5561')][string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer')][string]$Folder='Phone',[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='A')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review458\'+$Folder)
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$current='com.heartoftherain.review458'
$receipt=Get-Content -LiteralPath (Join-Path $out 'InstalledReceipt.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $out ('..\Build'+$BuildSuffix+'\BuildReceipt.json')) -Raw|ConvertFrom-Json
if($receipt.status -ne 'PASS_MANUAL_INSTALL458' -or $receipt.package -ne $current -or $receipt.apkSHA256 -ne $build.apkSha256){throw 'Final qualified manual Level45 required'}
$mainBefore=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
if($Folder -eq 'Phone' -and !$mainBefore.StartsWith('package:')){throw 'Preserved main phone app required'}
$removed=@()
foreach($review in @(457)){
 $prior='com.heartoftherain.review'+$review;$installed=(& $adb -s $Serial shell pm path $prior)-join ''
 if(!$installed.StartsWith('package:')){continue}
 $remote='/sdcard/Android/data/'+$prior+'/files'
 $raw=(& $adb -s $Serial shell ('if [ -f '+$remote+'/Review'+$review+'_Manual.json ]; then cat '+$remote+'/Review'+$review+'_Manual.json; else cat '+$remote+'/Review'+$review+'_Device.json; fi'))-join "`n"
 $r=$raw|ConvertFrom-Json
 if($r.mode -notin @('manual','auto')){throw 'Old QA report must be readable before exact-package removal'}
 [IO.File]::WriteAllText((Join-Path $out ('SupersededLevel45Review'+$review+'Archived.json')),$raw,[Text.UTF8Encoding]::new($false))
 & $adb -s $Serial uninstall $prior
 if($LASTEXITCODE -ne 0){throw ('Superseded QA removal failed: '+$prior)}
 $removed+=$prior
}
$mainAfter=(& $adb -s $Serial shell pm path com.heartoftherain.game)-join ''
$active=(& $adb -s $Serial shell pm path $current)-join ''
if($mainBefore -ne $mainAfter -or !$active.StartsWith('package:')){throw 'Main/current package retention mismatch'}
$result=[ordered]@{status='PASS_QA_CLEANUP458';serial=$Serial;removedPackages=$removed;retainedCurrent=$current;mainPackageUnchanged=$true;mainDataTouched=$false;previousReportsArchived=$true}
[IO.File]::WriteAllText((Join-Path $out 'CleanupReceipt.json'),($result|ConvertTo-Json -Depth 4),[Text.UTF8Encoding]::new($false))
'PASS: previous isolated tests archived/removed;manual Level45 and main app retained.'
