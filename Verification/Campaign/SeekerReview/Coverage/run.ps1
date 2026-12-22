param([switch]$Original,[string]$Assembly,[string]$Levels='all',[switch]$Scratch)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
if ([IO.Path]::GetPathRoot($root) -ne 'F:\') { throw 'F: workspace required.' }
$base=Join-Path $root '.verification-cache/SeekerReview/Coverage'
$label=if ($Original) { 'Original' } else { 'Updated' }
if (!$Assembly) {
    $Assembly=if($Original){"$base/Original.dll"}else{"$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll"}
}
if($Original -and (Get-FileHash -LiteralPath $Assembly).Hash -ne 'B4A18AFBFAE227AD51C110CFDEBDA869E95E4E3CCBCF6579F1C068FD75AA980F') { throw 'Select the original pre-fix assembly.' }
$work=Join-Path $base $label
New-Item -ItemType Directory -Force $work, "$base/Temp"| Out-Null
$env:TMP=$env:TEMP=$env:TMPDIR="$base/Temp"
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$base/Dotnet"
$env:NUGET_PACKAGES="$base/Packages"
$env:DOTNET_PROCESSOR_COUNT='2'
Copy-Item -LiteralPath $Assembly -Destination "$work/Assembly-CSharp.dll" -Force
Copy-Item -LiteralPath "$PSScriptRoot/../../Chapter10/PlayerReview/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Survey.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/Survey.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work $Levels
if ($LASTEXITCODE) { exit $LASTEXITCODE }
if($Levels -eq 'all' -and !$Scratch) {
    Copy-Item -LiteralPath "$work/Survey.zip" -Destination "$PSScriptRoot/$label.zip" -Force
    Copy-Item -LiteralPath "$work/Summary.json" -Destination "$PSScriptRoot/$label.json" -Force
}
