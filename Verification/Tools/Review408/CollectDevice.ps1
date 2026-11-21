param([string]$Serial='127.0.0.1:5561',[ValidateSet('Phone','LDPlayer')][string]$Folder='LDPlayer')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root ('Verification\Evidence\GoldenHeart\Review408\'+$Folder)
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$remote='/sdcard/Android/data/com.heartoftherain.review408/files'
New-Item -ItemType Directory -Force -Path $out|Out-Null
$done=$false;$last=''
foreach($n in 1..120){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue'
 $raw=(& $adb -s $Serial shell cat ($remote+'/Review408_Device.json') 2>$null)-join "`n"
 $code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){Start-Sleep -Seconds 2;continue}
 $r=$raw|ConvertFrom-Json
 [IO.File]::WriteAllText((Join-Path $out 'DeviceChecks.json'),$raw,[Text.UTF8Encoding]::new($false))
 if($r.status -ne $last){$r.status+' cases='+$r.cases.Count+' errors='+$r.errors+' exceptions='+$r.exceptions;$last=$r.status}
 if($r.status -like 'PASS_*' -or $r.status -like 'FAIL_*'){$done=$true;break}
 Start-Sleep -Seconds 2
}
if(!$done){throw 'Dariya device check timed out; partial results retained'}
foreach($name in $r.screenshots){
 $old=$ErrorActionPreference;$ErrorActionPreference='Continue'
 & $adb -s $Serial pull ($remote+'/'+$name) (Join-Path $out $name) 2>&1|Out-Null
 $code=$LASTEXITCODE;$ErrorActionPreference=$old
 if($code -ne 0){throw ('Device screenshot missing: '+$name)}
}
if($r.status -ne 'PASS_DARIYA408_DEVICE'){throw ('Dariya check failed: '+$r.error)}
'PASS_DARIYA408_DEVICE: natural, reduced, skip, suspension and cancellation cases'
