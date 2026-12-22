param([string]$Assembly = '', [switch]$Baseline)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../../../..").Path
$work = Join-Path $root '.verification-cache/PlayerReview451_500/Level455Tracks'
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
if (-not $Assembly) {
    $Assembly = if ($Baseline) { "$work/Before-Assembly-CSharp.dll" } else { "$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll" }
}
$hash=(Get-FileHash -LiteralPath $Assembly).Hash.ToLowerInvariant()
if ($Baseline -and $hash -ne "5db8f200048d8053dfe4b28ff47e5a094662f558a58d4f1ee10abd0b1d6e5119") {
    throw 'The archived baseline uses the pre-review script assembly.'
}
Copy-Item -LiteralPath $Assembly -Destination "$work/Assembly-CSharp.dll" -Force
Copy-Item -LiteralPath "$PSScriptRoot/../../Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Tracks455.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/Tracks455.cs").LastWriteTimeUtc = [DateTime]::UtcNow
$mode = if ($Baseline) { 'baseline' } else { 'current' }
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work $mode
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$target = if ($Baseline) { 'BeforeTracks.json' } else { 'Tracks.json' }
Copy-Item -LiteralPath "$work/Tracks.json" -Destination "$PSScriptRoot/$target" -Force
