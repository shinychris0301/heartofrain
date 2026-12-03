# Review297 staged schema126 switch. Default checks only; -Run performs guarded cutover.
param([switch]$Run)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$tool = 'C:\ProgramData\HeartOfTheRain\Review295Transport\live_switch297_prepared.py'
$switch = 'C:\ProgramData\HeartOfTheRain\Review297SwitchPrepared'
$serviceXml = 'C:\ProgramData\HeartOfTheRain\services\HOTRStaging.xml'

function RunGate([string]$operation) {
    & $python -B $tool $operation
    if ($LASTEXITCODE -ne 0) { throw "Review297 $operation failed." }
}

function WaitFor([string]$name, [string]$state, [int]$seconds) {
    (Get-Service -Name $name).WaitForStatus($state, [TimeSpan]::FromSeconds($seconds))
    if ((Get-Service -Name $name).Status.ToString() -ne $state) {
        throw "$name did not reach $state."
    }
}

function Ready {
    try { (Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 5).status -eq 'ready' }
    catch { $false }
}

function ProbeAsLocalService {
    $name = 'HOTRPreparedProbe297'
    $report = 'C:\ProgramData\HeartOfTheRain\staging-data\.review297-live-start-probe.json'
    $probe = 'C:\Apps\HeartOfTheRain\Campaign297\Backend\probe_owned_start297.py'
    if (Test-Path -LiteralPath $report) { throw 'Prepared probe report already exists.' }
    if (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue) { throw 'Prepared probe task already exists.' }
    $action = New-ScheduledTaskAction -Execute $python -Argument "-B $probe live"
    $account = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\LOCAL SERVICE' -LogonType ServiceAccount -RunLevel Highest
    Register-ScheduledTask -TaskName $name -Action $action -Principal $account | Out-Null
    try {
        Start-ScheduledTask -TaskName $name
        $deadline = (Get-Date).AddSeconds(45)
        while ((Get-Date) -lt $deadline -and -not (Test-Path -LiteralPath $report)) {
            Start-Sleep -Milliseconds 500
        }
        if (-not (Test-Path -LiteralPath $report)) { throw 'LocalService produced no startup report.' }
        $result = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
        Write-Output ('LOCAL SERVICE PRECHECK: ' + ($result | ConvertTo-Json -Compress))
        if ($result.status -ne 'PASS_LOCAL_SERVICE_START') { throw 'LocalService owned launcher failed.' }
    }
    finally {
        if ((Get-ScheduledTask -TaskName $name).State -eq 'Running') {
            Stop-ScheduledTask -TaskName $name
        }
        Unregister-ScheduledTask -TaskName $name -Confirm:$false
    }
}

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run from elevated VPS PowerShell.'
}
foreach ($path in @($python,$tool,$serviceXml,(Join-Path $switch 'HOTRStaging.candidate.xml'),
        (Join-Path $switch 'HOTRStaging.original.xml'))) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing: $path" }
}
RunGate 'preflight'
Write-Output 'CHECK PASS: live SDK125 ready; both workers and staged code verified.'
if (-not $Run) { return }

$switched = $false
try {
    # Close the public route first so no requests can write between migration and validation.
    Stop-Service -Name 'HOTRCaddy'
    WaitFor 'HOTRCaddy' 'Stopped' 60
    Stop-Service -Name 'HOTRStaging'
    WaitFor 'HOTRStaging' 'Stopped' 60
    RunGate 'migrate'
    ProbeAsLocalService
    Copy-Item -LiteralPath (Join-Path $switch 'HOTRStaging.candidate.xml') -Destination $serviceXml -Force
    Start-Service -Name 'HOTRStaging'
    WaitFor 'HOTRStaging' 'Running' 90
    $deadline = (Get-Date).AddSeconds(90)
    while ((Get-Date) -lt $deadline -and -not (Ready)) { Start-Sleep -Seconds 2 }
    if (-not (Ready)) { throw 'New service did not become ready.' }
    RunGate 'postcheck'
    Start-Service -Name 'HOTRCaddy'
    WaitFor 'HOTRCaddy' 'Running' 60
    Write-Output 'DEPLOY PASS: schema126 live; old clients remain pinned to the old worker; new versioned reservations are opt-in.'
    $switched = $true
}
catch {
    $failure = $_.Exception.Message
    Write-Warning "Cutover failed: $failure"
    if ((Get-Service -Name 'HOTRCaddy').Status -eq 'Running') {
        Stop-Service -Name 'HOTRCaddy'
        WaitFor 'HOTRCaddy' 'Stopped' 60
    }
    if ((Get-Service -Name 'HOTRStaging').Status -eq 'Running') {
        Stop-Service -Name 'HOTRStaging'
        WaitFor 'HOTRStaging' 'Stopped' 60
    }
    if (Test-Path -LiteralPath (Join-Path $switch 'migration.json') -PathType Leaf) {
        RunGate 'revert'
    }
    RunGate 'oldcheck'
    Start-Service -Name 'HOTRStaging'
    WaitFor 'HOTRStaging' 'Running' 90
    $deadline = (Get-Date).AddSeconds(90)
    while ((Get-Date) -lt $deadline -and -not (Ready)) { Start-Sleep -Seconds 2 }
    if (-not (Ready)) { throw 'Rollback service did not recover readiness.' }
    Start-Service -Name 'HOTRCaddy'
    WaitFor 'HOTRCaddy' 'Running' 60
    throw "DEPLOY ROLLED BACK: $failure"
}
if (-not $switched) { throw 'Cutover did not complete.' }
