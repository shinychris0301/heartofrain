$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$work = Join-Path $root '.verification-cache/Chapter10/PlayObstacles'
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
Copy-Item -LiteralPath "$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll" -Destination $work -Force
Copy-Item -LiteralPath "$PSScriptRoot/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/ObstacleContacts.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/ObstacleContacts.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work
if ($LASTEXITCODE) { exit $LASTEXITCODE }
if ((Import-Csv -LiteralPath "$work/ObstacleContacts.csv").Count -ne 50) { throw 'Expected a complete 50-board review.' }
Copy-Item -LiteralPath "$work/ObstacleContacts.csv","$work/ObstacleChecks.json" -Destination $PSScriptRoot -Force
