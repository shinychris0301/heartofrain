$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../../../..").Path
$work=Join-Path $root '.verification-cache/PlayerReview451_500/L455Analysis/Payload'
New-Item -ItemType Directory -Force $work, "$work/Temp" | Out-Null
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$work/Dotnet"
$env:NUGET_PACKAGES="$work/Packages"
$env:DOTNET_PROCESSOR_COUNT='1'
$env:TEMP=$env:TMP=$env:TMPDIR="$work/Temp"
Copy-Item -LiteralPath "$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll" -Destination $work -Force
Copy-Item -LiteralPath "$PSScriptRoot/../../../Checks/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Payload.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/Payload.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Copy-Item -LiteralPath "$work/Payload.json" -Destination $PSScriptRoot -Force

