$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
$work=Join-Path $root '.verification-cache/ComboReview301_400'
& "$PSScriptRoot/../Chapter6/PlayerReview/run.ps1" -ComboStudy -Work $work -RunName Paired
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$audit=Join-Path $work 'FloorAudit'
$null=New-Item -ItemType Directory -Force $audit,"$work/RouteTemp"
Copy-Item -LiteralPath "$PSScriptRoot/FloorPlayback/Program.cs" -Destination "$audit/Program.cs" -Force
Copy-Item -LiteralPath "$PSScriptRoot/FloorPlayback/Audit.csproj.template" -Destination "$audit/Audit.csproj" -Force
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$work/Dotnet"
$env:NUGET_PACKAGES="$work/Packages"
$env:TEMP="$work/RouteTemp"
$env:TMP=$env:TEMP
dotnet run --project "$audit/Audit.csproj" --configuration Release --artifacts-path "$audit/Build" -- $root
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& "$root/.venv/Scripts/python.exe" -B "$PSScriptRoot/publish_paired.py"
exit $LASTEXITCODE
