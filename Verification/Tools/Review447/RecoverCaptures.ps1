param([ValidateSet(5037,5051,5052)][int]$Port=5051)
$ErrorActionPreference='Stop'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe';$serial='0O65604F32201CFE';$pkg='com.heartoftherain.review447'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review447\Phone'
$remote='/sdcard/Android/data/'+$pkg+'/files'
$build=Get-Content -LiteralPath (Join-Path $out '..\BuildC\BuildReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
$raw=(& $adb -P $Port -s $serial shell cat ($remote+'/Review447_Device.json'))-join "`n"
if($LASTEXITCODE -ne 0){throw 'Phone report unavailable;no input or reset performed'}
$report=$raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL35_DEVICE447' -or !$report.finalWon -or !$report.retryPassed -or !$report.outsideBlockedPassed -or !$report.legacyResourcePassed -or $report.petalFrames -le 0 -or $report.actions -ne 14){throw 'Complete flower/grass clear and retry required'}
$installed=((& $adb -P $Port -s $serial shell pm path $pkg)-join '').Trim().Replace('package:','')
if(!$installed.StartsWith('/data/app/') -or !$installed.EndsWith('/base.apk')){throw 'Unexpected own package path'}
$hash=((& $adb -P $Port -s $serial shell sha256sum $installed)-join '').Split(' ')[0]
if($hash -ne $build.apkSha256){throw 'Phone APK is not final C'}
$records=@()
foreach($name in $report.screenshots){
 if($name -notmatch '^[A-Za-z0-9]+\.png$'){throw 'Unexpected own capture name'}
 $expected=((& $adb -P $Port -s $serial shell sha256sum ($remote+'/'+$name))-join '').Split(' ')[0]
 if($expected -notmatch '^[0-9a-f]{64}$'){throw ('Remote hash missing: '+$name)}
 $destination=Join-Path $out $name
 & $adb -P $Port -s $serial pull ($remote+'/'+$name) $destination
 if($LASTEXITCODE -ne 0 -or (Get-FileHash -LiteralPath $destination).Hash.ToLowerInvariant() -ne $expected){throw ('Capture pull/hash mismatch: '+$name)}
 $records+=[ordered]@{file=$name;sha256=$expected}
}
[IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
$receipt=[ordered]@{status='PASS_CAPTURE_RECOVERY447';apkSha256=$hash;adbPort=$Port;reportStatus=$report.status;acceptedActions=$report.actions;gestureReplay=$false;reason='USB transport dropped during original CollectDevice capture pulls after the fresh outside/first gesture dispatch and completed clear/retry.';captures=$records}
[IO.File]::WriteAllText((Join-Path $out 'CaptureRecovery.json'),($receipt|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
$scope=[ordered]@{firstInput='Actual OS outside-mask tap and ordinary swipe in original CollectDevice run';remaining='Normal-speed checked GameplayScreen handlers';routeActions=14;startingPowers=0;toolsSpent=0;mainProfileTouched=$false;level36Started=$false;captureRecoveryOnly=$true}
[IO.File]::WriteAllText((Join-Path $out 'ExecutionScope.json'),($scope|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
'PASS: final C receipt and all original phone captures recovered without replaying inputs.'
