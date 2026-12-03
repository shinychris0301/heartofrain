# Stopped, copy-only SDK125 history rehearsal. Run on the Windows VPS in elevated PowerShell.
# Default is preflight only. -Run stops HOTRStaging briefly, makes a private VPS backup,
# migrates and rolls back a separate copy, then restarts the original service.
param([switch]$Run)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$SharedRoot = 'C:\ProgramData\HeartOfTheRain\Review275Inputs'
$HostedBackend = 'C:\Apps\HeartOfTheRain\Monetization126\Backend'
$Python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$Manifest = 'C:\ProgramData\HeartOfTheRain\services\staging-manifest.json'
$Archive = 'C:\ProgramData\HeartOfTheRain\ReplayArchive271'
$Candidate = Join-Path $SharedRoot 'Verification\Campaign\Current269\ServerLevelCatalog.DRAFT.json'
$Runner = Join-Path $SharedRoot 'Verification\Tools\Review275\hosted_snapshot.py'
$BackupRoot = 'C:\ProgramData\HeartOfTheRain\Review275Backup'
$Service = 'HOTRStaging'

function Sha([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
function Ready {
    try { (Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 8).status -eq 'ready' }
    catch { $false }
}

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run in an elevated VPS PowerShell session.'
}
foreach ($path in @($Python,$Manifest,$Candidate,$Runner,
        (Join-Path $HostedBackend 'config\levels.json'),
        (Join-Path $Archive 'receipt.json'),
        (Join-Path $SharedRoot 'Backend\hotr_backend\campaign_history_migration271.py'),
        (Join-Path $SharedRoot 'Backend\hotr_backend\campaign_history_audit247.py'))) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing required input: $path" }
}
if ((Sha (Join-Path $HostedBackend 'config\levels.json')) -ne 'af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84') {
    throw 'Hosted catalog changed; review before proceeding.'
}
if ((Sha $Candidate) -ne '7470cc0ffece1691f08bff797294a94563012240737e7b6f81c9a727b9b79a0c') {
    throw 'Draft candidate changed; review before proceeding.'
}
$manifestValue = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
if ($manifestValue.replay.approvalSHA256 -ne 'cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43') {
    throw 'Hosted worker approval changed; review before proceeding.'
}
if ((Get-Service -Name $Service).Status -ne 'Running' -or -not (Ready)) {
    throw 'Staging service must be running and ready before the rehearsal.'
}
& $Python -B $Runner --preflight $Manifest $HostedBackend
if ($LASTEXITCODE -ne 0) { throw "Live read-only SDK125 preflight failed (exit $LASTEXITCODE)." }
Write-Output 'CHECK PASS: hosted catalog, worker approval, inputs and readiness match. No files changed.'
if (-not $Run) { return }

$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddHHmmss')
$destination = Join-Path $BackupRoot $stamp
if (Test-Path -LiteralPath $destination) { throw 'Backup destination already exists.' }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
& icacls.exe $destination /inheritance:r | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not restrict backup inheritance.' }
& icacls.exe $destination /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not restrict backup ACL.' }

$runSucceeded = $false
try {
    Stop-Service -Name $Service
    (Get-Service -Name $Service).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
    $serviceInfo = Get-CimInstance Win32_Service -Filter "Name='$Service'"
    if ($serviceInfo.State -ne 'Stopped' -or $serviceInfo.ProcessId -ne 0) {
        throw 'Service process did not stop cleanly.'
    }
    & $Python -B $Runner $Manifest $HostedBackend (Join-Path $SharedRoot 'Backend') `
        $Archive $Candidate $destination
    if ($LASTEXITCODE -ne 0) { throw "Copy rehearsal failed (exit $LASTEXITCODE)." }
    $runSucceeded = $true
}
finally {
    if ((Get-Service -Name $Service).Status -ne 'Running') {
        Start-Service -Name $Service
        (Get-Service -Name $Service).WaitForStatus('Running', [TimeSpan]::FromSeconds(90))
    }
}
$deadline = (Get-Date).AddSeconds(90)
while ((Get-Date) -lt $deadline -and -not (Ready)) { Start-Sleep -Seconds 2 }
if (-not (Ready)) { throw 'HOTRStaging restarted but local readiness did not recover.' }
if (-not $runSucceeded) { throw 'Copy rehearsal did not complete.' }
Write-Output "REHEARSAL PASS: original service ready. Private backup: $destination"
Write-Output 'No hosted schema, catalog, worker or APK was changed.'
