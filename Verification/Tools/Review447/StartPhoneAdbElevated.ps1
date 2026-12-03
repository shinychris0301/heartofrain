param([switch]$Check)
$ErrorActionPreference='Stop'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$interface=Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -eq 'USB\VID_22D9&PID_2769&MI_00\7&30127571&0&0000' -and $_.Status -eq 'OK' }
$phone=Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -eq 'USB\VID_22D9&PID_2769\0O65604F32201CFE' -and $_.Status -eq 'OK' }
if(@($interface).Count -ne 1 -or @($phone).Count -ne 1){throw 'Verified realme serial and its exact healthy ADB interface required'}
if($Check){'CHECK PASS: exact realme interface and serial;only a transient ADB server on5051.';exit 0}
$principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Windows administrator consent required'}
if(Get-NetTCPConnection -State Listen -LocalPort 5051 -ErrorAction SilentlyContinue){throw 'Dedicated5051 must be stopped before launch'}
$work='E:\HOTR_BuildTemp\Review447\PhoneAdb'
New-Item -ItemType Directory -Force -Path $work,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:ADB_TRACE=$null;$env:ADB_LIBUSB='1'
& $adb -P 5051 start-server
if($LASTEXITCODE -ne 0){throw 'Dedicated phone ADB start failed'}
[IO.File]::WriteAllText((Join-Path $work 'Started.json'),'{"status":"STARTED_DEDICATED_PHONE_ADB447","port":5051,"driverChanged":false,"registryChanged":false,"mainDataTouched":false}')
