# Apply only the two in-level coin-tool routes to the existing staging service.
# Elevated VPS PowerShell: .\Deploy142ToolBuy.ps1 -Check, then .\Deploy142ToolBuy.ps1
param([switch]$Check)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$Backend='C:\Apps\HeartOfTheRain\Monetization126\Backend'
$Source=Join-Path $Backend 'hotr_backend'
$Python='C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$Service='HOTRStaging'
$Wallet=Join-Path $Source 'wallet.py'
$Api=Join-Path $Source 'api.py'
$OldWallet=@'
            elif operation == 'tool':
                if state != 'Started' or values[6 + request.tool] <= 0:
'@
$BuyWallet=@'
            elif operation == 'buy_tool':
                if state != 'Started':
                    raise ServiceError(409, 'attempt_state_conflict')
                price = (300, 400, 500, 600)[request.tool]
                if values[0] < price:
                    raise ServiceError(409, 'insufficient_coins')
                delta[0] = -price
                delta[6 + request.tool] = 1
'@
$OldApi=@'
    @app.post('/v1/attempts/{attempt_id}/tools')
    def spend_tool(attempt_id: str, request: SpendTool, current=Depends(actor)):
        return wallet.command(current, attempt_id, 'tool', request)
'@
$BuyApi=@'

    @app.post('/v1/attempts/{attempt_id}/tools/buy')
    def buy_tool(attempt_id: str, request: SpendTool, current=Depends(actor)):
        return wallet.command(current, attempt_id, 'buy_tool', request)
'@
function ReadNormalized([string]$Path){
    return [IO.File]::ReadAllText($Path).Replace("`r`n","`n")
}
function ReplaceOnce([string]$Text,[string]$Old,[string]$New,[string]$Name){
    if($Text.IndexOf($Old,[StringComparison]::Ordinal) -lt 0 -or
       $Text.IndexOf($Old,$Text.IndexOf($Old,[StringComparison]::Ordinal)+1,[StringComparison]::Ordinal) -ge 0){
        throw "Unexpected staging source shape: $Name"
    }
    return $Text.Replace($Old,$New)
}
foreach($path in @($Wallet,$Api,$Python)){if(-not (Test-Path -LiteralPath $path -PathType Leaf)){throw "Missing $path"}}
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run elevated on the VPS.'}
$health=Invoke-RestMethod -Uri 'http://127.0.0.1:8751/healthz' -TimeoutSec 10
if($health.mode -ne 'staging' -or $health.productionEnabled){throw 'Refusing to patch a non-staging service.'}
$walletText=ReadNormalized $Wallet
$apiText=ReadNormalized $Api
if($walletText.Contains("elif operation == 'buy_tool'") -or $apiText.Contains("/tools/buy")){
    if($walletText.Contains($BuyWallet) -and $apiText.Contains($BuyApi)){Write-Output 'Tool purchase route already present; no files changed.';exit 0}
    throw 'A partial or different tool-purchase route is present.'
}
$nextWallet=ReplaceOnce $walletText $OldWallet ($BuyWallet+"`n"+$OldWallet) 'wallet.py'
$nextApi=ReplaceOnce $apiText $OldApi ($OldApi+"`n"+$BuyApi) 'api.py'
Write-Output "Current wallet SHA-256: $((Get-FileHash -LiteralPath $Wallet -Algorithm SHA256).Hash)"
Write-Output "Current API SHA-256: $((Get-FileHash -LiteralPath $Api -Algorithm SHA256).Hash)"
if($Check){Write-Output 'CHECK PASS: both guarded insertion points match; no files changed.';exit 0}
$stamp=(Get-Date).ToUniversalTime().ToString('yyyyMMddHHmmss')
$backup=Join-Path 'C:\ProgramData\HeartOfTheRain\Review142Backup' $stamp
New-Item -ItemType Directory -Path $backup -Force | Out-Null
Copy-Item -LiteralPath $Wallet -Destination (Join-Path $backup 'wallet.py')
Copy-Item -LiteralPath $Api -Destination (Join-Path $backup 'api.py')
$utf8=New-Object System.Text.UTF8Encoding($false)
try{
    Stop-Service -Name $Service
    [IO.File]::WriteAllText(($Wallet+'.review142.tmp'),$nextWallet,$utf8)
    [IO.File]::WriteAllText(($Api+'.review142.tmp'),$nextApi,$utf8)
    Move-Item -LiteralPath ($Wallet+'.review142.tmp') -Destination $Wallet -Force
    Move-Item -LiteralPath ($Api+'.review142.tmp') -Destination $Api -Force
    & $Python -B -m py_compile $Wallet $Api
    if($LASTEXITCODE -ne 0){throw 'Python compile failed.'}
    Start-Service -Name $Service
    $ready=$false
    for($n=0;$n -lt 45;$n++){
        try{if((Invoke-RestMethod -Uri 'http://127.0.0.1:8751/readyz' -TimeoutSec 5).status -eq 'ready'){$ready=$true;break}}catch{}
        Start-Sleep -Seconds 2
    }
    if(-not $ready){throw 'Staging readiness failed.'}
    $openapi=Invoke-RestMethod -Uri 'http://127.0.0.1:8751/openapi.json' -TimeoutSec 10
    if(-not ($openapi.paths.PSObject.Properties.Name -contains '/v1/attempts/{attempt_id}/tools/buy')){throw 'New route absent from OpenAPI.'}
    Write-Output "DEPLOY PASS: staging ready and tool-purchase route present. Backup: $backup"
}catch{
    $reason=$_
    Stop-Service -Name $Service -ErrorAction SilentlyContinue
    Copy-Item -LiteralPath (Join-Path $backup 'wallet.py') -Destination $Wallet -Force
    Copy-Item -LiteralPath (Join-Path $backup 'api.py') -Destination $Api -Force
    Start-Service -Name $Service
    throw "Deployment rolled back: $reason"
}
