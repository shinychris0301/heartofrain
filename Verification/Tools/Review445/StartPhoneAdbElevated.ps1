param([switch]$Check)
$ErrorActionPreference='Stop'
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$work='E:\HOTR_BuildTemp\Review445\PhoneAdb'
$phone=Get-PnpDevice -PresentOnly | Where-Object { $_.FriendlyName -eq 'ADB Interface' -and $_.Status -eq 'OK' -and $_.InstanceId -match '^USB\\VID_22D9&PID_2765&MI_01\\' }
if(@($phone).Count -ne 1){throw 'Exactly one healthy realme USB ADB interface required'}
if(!(Test-Path -LiteralPath $adb)){throw 'Established E: SDK adb.exe missing'}
if($Check){'CHECK PASS: healthy realme interface; established E: SDK; dedicated port5051. Start requires Windows administrator consent. No changes made.';exit 0}
$principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run this helper only after approving its Windows administrator prompt'}
if(Get-NetTCPConnection -State Listen -LocalPort 5051 -ErrorAction SilentlyContinue){throw 'Dedicated port5051 must be stopped before elevated launch'}
New-Item -ItemType Directory -Force -Path $work,(Join-Path $work 'Temp') | Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:ADB_TRACE=$null
& $adb -P 5051 start-server
if($LASTEXITCODE -ne 0){throw 'Dedicated elevated ADB server failed'}
$result=[ordered]@{status='STARTED_DEDICATED_PHONE_ADB445';port=5051;windowsDriverChanged=$false;mainAppDataTouched=$false;scope='Transient administrator ADB server only;no registry or driver changes'}
[IO.File]::WriteAllText((Join-Path $work 'Started.json'),($result|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
Write-Output 'Dedicated phone ADB server started. Driver settings and app data were not changed.'
