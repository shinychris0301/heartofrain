# Short gated diagnostic on the VPS: migrated authority is probed under
# LocalService while Caddy is stopped, then always rolled back to SDK125.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$switchTool = 'C:\ProgramData\HeartOfTheRain\Review295Transport\live_switch297_diagnostic2.py'
$probe = 'C:\Apps\HeartOfTheRain\Campaign297\Backend\probe_owned_start297.py'
$report = 'C:\ProgramData\HeartOfTheRain\staging-data\.review297-live-start-probe.json'
$switch = 'C:\ProgramData\HeartOfTheRain\Review297SwitchDiagnostic2'

function Gate([string]$mode) {
    & $python -B $switchTool $mode
    if ($LASTEXITCODE -ne 0) { throw "Guard $mode failed." }
}

function WaitState([string]$name,[string]$state) {
    (Get-Service $name).WaitForStatus($state,[TimeSpan]::FromSeconds(90))
}

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Elevated VPS PowerShell required.'
}
if (Test-Path -LiteralPath $report) { throw 'Diagnostic report already exists.' }
Gate 'preflight'
$migrated = $false
try {
    Stop-Service HOTRCaddy
    WaitState HOTRCaddy Stopped
    Stop-Service HOTRStaging
    WaitState HOTRStaging Stopped
    Gate 'migrate'
    $migrated = $true
    $name = 'HOTRLiveStartProbe297'
    if (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue) {
        throw 'Diagnostic task already exists.'
    }
    $action = New-ScheduledTaskAction -Execute $python -Argument "-B $probe live"
    $account = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\LOCAL SERVICE' -LogonType ServiceAccount -RunLevel Highest
    Register-ScheduledTask -TaskName $name -Action $action -Principal $account | Out-Null
    try {
        Start-ScheduledTask -TaskName $name
        $deadline = (Get-Date).AddSeconds(45)
        while ((Get-Date) -lt $deadline -and -not (Test-Path -LiteralPath $report)) {
            Start-Sleep -Milliseconds 500
        }
        if (-not (Test-Path -LiteralPath $report)) { throw 'LocalService probe produced no report.' }
        $result = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
        Write-Output ('LOCAL SERVICE PROBE: ' + ($result | ConvertTo-Json -Compress))
    }
    finally {
        if ((Get-ScheduledTask -TaskName $name).State -eq 'Running') {
            Stop-ScheduledTask -TaskName $name
        }
        Unregister-ScheduledTask -TaskName $name -Confirm:$false
    }
}
finally {
    if ((Get-Service HOTRStaging).Status -eq 'Running') {
        Stop-Service HOTRStaging
        WaitState HOTRStaging Stopped
    }
    if ((Get-Service HOTRCaddy).Status -eq 'Running') {
        Stop-Service HOTRCaddy
        WaitState HOTRCaddy Stopped
    }
    if ($migrated) { Gate 'revert' }
    Gate 'oldcheck'
    Start-Service HOTRStaging
    WaitState HOTRStaging Running
    $deadline = (Get-Date).AddSeconds(90)
    $ready = $false
    while ((Get-Date) -lt $deadline) {
        try { $ready = (Invoke-RestMethod 'http://127.0.0.1:8751/readyz' -TimeoutSec 5).status -eq 'ready' }
        catch { $ready = $false }
        if ($ready) { break }
        Start-Sleep -Seconds 2
    }
    if (-not $ready) { throw 'Old service not ready after diagnostic rollback.' }
    Start-Service HOTRCaddy
    WaitState HOTRCaddy Running
    Write-Output 'DIAGNOSTIC ROLLBACK PASS: original SDK125 service and Caddy restored.'
}
