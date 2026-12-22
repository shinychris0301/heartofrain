param([string]$Assembly = '')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../../../..").Path
$work = Join-Path $root '.verification-cache/PlayerReview451_500/ContactAudit'
New-Item -ItemType Directory -Force $work, "$work/Temp" | Out-Null
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
$env:DOTNET_CLI_HOME = "$work/Dotnet"
$env:NUGET_PACKAGES = "$work/Packages"
$env:DOTNET_PROCESSOR_COUNT = '2'
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
if (!$Assembly) { $Assembly = "$root/.verification-cache/PlayerReview451_500/Level455Tracks/Before-Assembly-CSharp.dll" }

$hash=(Get-FileHash -LiteralPath $Assembly).Hash.ToLowerInvariant()
if ($hash -ne "5db8f200048d8053dfe4b28ff47e5a094662f558a58d4f1ee10abd0b1d6e5119") {
    throw 'The archived baseline uses the pre-review script assembly.'
}
Copy-Item -LiteralPath $Assembly -Destination "$work/Assembly-CSharp.dll" -Force
Copy-Item -LiteralPath "$root/Verification/Campaign/Chapter10/PlayerReview/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/ContactAudit.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/ContactAudit.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Copy-Item -LiteralPath "$work/ContactAudit.json" -Destination $PSScriptRoot -Force
