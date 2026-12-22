param([int]$Samples=90,[string]$Levels='', [int]$FirstSample=0, [int]$Workers=2,[switch]$Witness)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$work=Join-Path $root '.verification-cache/PlayerReview451_500/Study'
if ($Witness) { $work=Join-Path $root '.verification-cache/PlayerReview451_500/StudyWitness' }
if ([IO.Path]::GetPathRoot($work) -ne 'F:\') { throw 'The review workspace must be on F:.' }
New-Item -ItemType Directory -Force $work,"$work/Temp" | Out-Null
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$work/Dotnet"
$env:NUGET_PACKAGES="$work/Packages"
$env:TEMP="$work/Temp"
$env:TMP=$env:TEMP
$env:TMPDIR=$env:TEMP
$env:DOTNET_PROCESSOR_COUNT=[string][Math]::Max(1,[Math]::Min(2,$Workers))
$runtime="$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll"
# Replay the exact assembly frozen for the player, even if the Editor has
# compiled a later build in the meantime.
if ($Witness) {
    $runtime="$root/.verification-cache/PlayerReview451_500/Study/Assembly-CSharp.dll"
    if (!(Test-Path -LiteralPath $runtime)) { throw 'Run the paired player before the winning routes.' }
}
Copy-Item -LiteralPath $runtime -Destination "$work/Assembly-CSharp.dll" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Study.csproj.template" -Destination "$work/Study.csproj" -Force
$source=if ($Witness) { 'Witness.cs' } else { 'Player.cs' }
Copy-Item -LiteralPath "$PSScriptRoot/$source" -Destination "$work/Player.cs" -Force
if (!$Levels) { $Levels='all' }
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work $Samples $Levels $FirstSample $Workers
exit $LASTEXITCODE
