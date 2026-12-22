$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$working = Join-Path $projectRoot '.verification-cache/ComboReview301_400'
$env:DOTNET_NOLOGO = '1'
$env:HOTR_COMBO_ROOT = $projectRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
$env:DOTNET_CLI_HOME = Join-Path $working 'Dotnet'
$env:NUGET_PACKAGES = Join-Path $working 'Packages'
$env:TEMP = Join-Path $working 'RouteTemp'
$env:TMP = $env:TEMP
$null = New-Item -ItemType Directory -Force $env:TEMP
$routeDir = Join-Path $working 'DeviceRoutes'
$buildDir = Join-Path $working 'RouteProject'
$null = New-Item -ItemType Directory -Force $buildDir
$project = Join-Path $buildDir 'ReplayCombinations.csproj'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ReplayCombinations.csproj.template') -Destination $project -Force
dotnet run --project $project --configuration Release --artifacts-path (Join-Path $working 'Compiled') -- $projectRoot $routeDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& (Join-Path $projectRoot '.venv/Scripts/python.exe') -B (Join-Path $PSScriptRoot 'publish.py') $routeDir
exit $LASTEXITCODE
