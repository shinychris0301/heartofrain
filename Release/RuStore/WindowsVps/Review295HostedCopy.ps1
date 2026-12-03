# VPS-only, copy-only schema126 worker rehearsal. Default is read-only preflight.
# -Run briefly stops HOTRStaging for a fresh private SQLite snapshot, restarts
# the original service, then migrates/tests/rolls back a separate disk copy.
param([switch]$Run)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$InputRoot = 'C:\ProgramData\HeartOfTheRain\Review295Inputs'
$Runner = Join-Path $InputRoot 'hosted_rehearsal.py'
$Manifest = 'C:\ProgramData\HeartOfTheRain\services\staging-manifest.json'
$HostedBackend = 'C:\Apps\HeartOfTheRain\Monetization126\Backend'
$OldArchive = 'C:\ProgramData\HeartOfTheRain\ReplayArchive271'
$Python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$BackupRoot = 'C:\ProgramData\HeartOfTheRain\Review295Backup'
$Service = 'HOTRStaging'

function Ready {
    try { (Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 8).status -eq 'ready' }
    catch { $false }
}

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run in an elevated VPS PowerShell session.'
}
foreach ($path in @($Runner,$Manifest,$Python,(Join-Path $OldArchive 'approval.json'),
        (Join-Path $InputRoot 'InputManifest.json'),
        (Join-Path $HostedBackend 'config\levels.json'))) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing required input: $path" }
}
if ((Get-Service -Name $Service).Status -ne 'Running' -or -not (Ready)) {
    throw 'Original staging service must be running and ready.'
}
& $Python -B $Runner preflight $InputRoot $Manifest $HostedBackend $OldArchive
if ($LASTEXITCODE -ne 0) { throw "Read-only preflight failed (exit $LASTEXITCODE)." }
Write-Output 'CHECK PASS: pinned inputs, live SDK125 history and readiness passed; no live files changed.'
if (-not $Run) { return }

$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddHHmmss')
$destination = Join-Path $BackupRoot $stamp
if (Test-Path -LiteralPath $destination) { throw 'Backup destination already exists.' }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
& icacls.exe $destination /inheritance:r | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not restrict backup inheritance.' }
& icacls.exe $destination /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not restrict backup ACL.' }

$snapshotSucceeded = $false
try {
    Stop-Service -Name $Service
    (Get-Service -Name $Service).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
    $serviceInfo = Get-CimInstance Win32_Service -Filter "Name='$Service'"
    if ($serviceInfo.State -ne 'Stopped' -or $serviceInfo.ProcessId -ne 0) {
        throw 'Service process did not stop cleanly.'
    }
    & $Python -B $Runner snapshot $InputRoot $Manifest $HostedBackend $OldArchive $destination
    if ($LASTEXITCODE -ne 0) { throw "Fresh snapshot failed (exit $LASTEXITCODE)." }
    $snapshotSucceeded = $true
}
finally {
    if ((Get-Service -Name $Service).Status -ne 'Running') {
        Start-Service -Name $Service
        (Get-Service -Name $Service).WaitForStatus('Running', [TimeSpan]::FromSeconds(90))
    }
}
$deadline = (Get-Date).AddSeconds(90)
while ((Get-Date) -lt $deadline -and -not (Ready)) { Start-Sleep -Seconds 2 }
if (-not (Ready)) { throw 'Original service did not recover readiness.' }
if (-not $snapshotSucceeded) { throw 'Snapshot did not complete.' }

& $Python -B $Runner rehearse $InputRoot $Manifest $HostedBackend $OldArchive $destination
if ($LASTEXITCODE -ne 0) { throw "Disk-copy rehearsal failed (exit $LASTEXITCODE)." }
Write-Output "COPY PASS: original staging service ready; private backup: $destination"
Write-Output 'No live database schema, catalog, worker or APK changed.'
