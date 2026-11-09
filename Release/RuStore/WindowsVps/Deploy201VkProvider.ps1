# Run on the Windows VPS in elevated PowerShell. Use -Check first.
# Changes only the staged VK provider endpoint and OAuth code-exchange shape.
param([switch]$Check)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Backend = 'C:\Apps\HeartOfTheRain\Monetization126\Backend'
$Provider = Join-Path $Backend 'hotr_backend\vk_provider.py'
$Python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$Service = 'HOTRStaging'
$OldOrigin = "VK_ORIGIN = 'https://id.vk.com'"
$NewOrigin = "VK_ORIGIN = 'https://id.vk.ru'"
$OldExchange = @'
            token = await self._post(client, '/oauth2/auth', {
                'grant_type': 'authorization_code', 'client_id': self.configuration.client_id,
                'redirect_uri': self.configuration.redirect_uri, 'code_verifier': verifier,
                'device_id': device_id, 'state': state, 'code': code,
            }, deadline)
'@
$NewExchange = @'
            # Match VK ID's Web SDK: exchange context in the URL query,
            # authorization code alone in the form body.
            exchange = '/oauth2/auth?' + urlencode({
                'grant_type': 'authorization_code', 'client_id': self.configuration.client_id,
                'redirect_uri': self.configuration.redirect_uri, 'code_verifier': verifier,
                'device_id': device_id, 'state': state,
            })
            token = await self._post(client, exchange, {'code': code}, deadline)
'@

function Replace-Once([string]$Text, [string]$Before, [string]$After, [string]$Label) {
    $first = $Text.IndexOf($Before, [StringComparison]::Ordinal)
    if ($first -lt 0 -or $Text.IndexOf($Before, $first + 1, [StringComparison]::Ordinal) -ge 0) {
        throw "Unexpected VK provider source: $Label"
    }
    return $Text.Replace($Before, $After)
}

foreach ($path in @($Provider, $Python)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path" }
}
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run elevated on the VPS.'
}
$serviceState = Get-Service -Name $Service -ErrorAction Stop
if ($serviceState.Status -ne 'Running') { throw 'Staging service must already be running.' }
$health = Invoke-RestMethod -Uri 'http://127.0.0.1:8751/healthz' -TimeoutSec 10
if ($health.mode -ne 'staging' -or $health.productionEnabled) {
    throw 'Refusing to change a non-staging service.'
}
$ready = Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 10
if ($ready.status -ne 'ready') { throw 'Staging readiness is not healthy.' }

$original = [IO.File]::ReadAllText($Provider, ([System.Text.UTF8Encoding]::new($false, $true)))
if ($original.Contains("`r") -and $original.Replace("`r`n", '').Contains("`r")) {
    throw 'Mixed or invalid VK provider line endings.'
}
$newline = if ($original.Contains("`r`n")) { "`r`n" } else { "`n" }
$normalized = $original.Replace("`r`n", "`n")
$hasOldOrigin = $normalized.Contains($OldOrigin)
$hasNewOrigin = $normalized.Contains($NewOrigin)
$hasOldExchange = $normalized.Contains($OldExchange)
$hasNewExchange = $normalized.Contains($NewExchange)
if ($hasNewOrigin -and $hasNewExchange -and -not $hasOldOrigin -and -not $hasOldExchange) {
    Write-Output 'VK provider update already present; no files changed.'
    exit 0
}
if (-not ($hasOldOrigin -and $hasOldExchange) -or $hasNewOrigin -or $hasNewExchange) {
    throw 'Unknown or partially updated VK provider. No files changed.'
}
$next = Replace-Once $normalized $OldOrigin $NewOrigin 'origin'
$next = Replace-Once $next $OldExchange $NewExchange 'token exchange'
if ($newline -eq "`r`n") { $next = $next.Replace("`n", "`r`n") }
$currentHash = (Get-FileHash -LiteralPath $Provider -Algorithm SHA256).Hash
Write-Output "Current VK provider SHA-256: $currentHash"
if ($Check) {
    Write-Output 'CHECK PASS: two exact VK provider changes prepared; no files changed.'
    exit 0
}

$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddHHmmss')
$backup = Join-Path 'C:\ProgramData\HeartOfTheRain\Review201Backup' $stamp
New-Item -ItemType Directory -Path $backup -Force | Out-Null
Copy-Item -LiteralPath $Provider -Destination (Join-Path $backup 'vk_provider.py')
$temp = $Provider + '.review201.tmp'
$utf8 = [System.Text.UTF8Encoding]::new($false)
try {
    Stop-Service -Name $Service
    [IO.File]::WriteAllText($temp, $next, $utf8)
    Move-Item -LiteralPath $temp -Destination $Provider -Force
    & $Python -B -m py_compile $Provider
    if ($LASTEXITCODE -ne 0) { throw 'Python compile failed.' }
    Start-Service -Name $Service
    $healthy = $false
    $lastIssue = 'no readiness response'
    for ($attempt = 0; $attempt -lt 150; $attempt++) {
        try {
            $readyResponse = Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 5
            if ($readyResponse.status -eq 'ready') { $healthy = $true; break }
            $lastIssue = 'readiness status ' + [string]$readyResponse.status
        } catch { $lastIssue = $_.Exception.GetType().Name }
        Start-Sleep -Seconds 2
    }
    if (-not $healthy) { throw "Staging readiness failed after restart: $lastIssue" }
    $openapi = Invoke-RestMethod -Uri 'http://127.0.0.1:8751/openapi.json' -TimeoutSec 10
    if (-not ($openapi.paths.PSObject.Properties.Name -contains '/v1/identity/vk/callback')) {
        throw 'VK callback route absent after restart.'
    }
    Write-Output "DEPLOY PASS: staging ready with updated VK provider. Backup: $backup"
} catch {
    $reason = $_
    Stop-Service -Name $Service -ErrorAction SilentlyContinue
    Copy-Item -LiteralPath (Join-Path $backup 'vk_provider.py') -Destination $Provider -Force
    Start-Service -Name $Service
    $recovered = $false
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        try {
            if ((Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 5).status -eq 'ready') {
                $recovered = $true
                break
            }
        } catch {}
        Start-Sleep -Seconds 2
    }
    if (-not $recovered) { throw "VK provider rollback restored source but staging is not ready: $reason" }
    throw "VK provider deployment rolled back: $reason"
} finally {
    if (Test-Path -LiteralPath $temp -PathType Leaf) { Remove-Item -LiteralPath $temp -Force }
}
