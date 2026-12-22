$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$work = Join-Path $root '.verification-cache/Chapter10/Tutorials/Tools'
New-Item -ItemType Directory -Force $work, "$work/Temp" | Out-Null
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
$env:DOTNET_CLI_HOME = "$work/Dotnet"
$env:NUGET_PACKAGES = "$work/Packages"
$env:DOTNET_PROCESSOR_COUNT = '1'
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
Copy-Item -LiteralPath "$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll" -Destination $work -Force
Copy-Item -LiteralPath "$PSScriptRoot/../Checks/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/ToolExamples.cs" -Destination $work -Force
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work
if ($LASTEXITCODE) { exit $LASTEXITCODE }
New-Item -ItemType Directory -Force "$PSScriptRoot/Tutorials" | Out-Null
Copy-Item -LiteralPath "$work/ToolExamples.json" -Destination "$PSScriptRoot/Tutorials" -Force
