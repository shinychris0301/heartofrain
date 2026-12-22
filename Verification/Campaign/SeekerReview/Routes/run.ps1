param([switch]$Baseline,[switch]$LiveQA,[string]$Assembly='')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$base=Join-Path $root '.verification-cache/SeekerReview/Routes'
if([IO.Path]::GetPathRoot($base) -ne 'F:\'){throw 'Use F: for verification workspace'}
$flavor=if($Baseline){'Baseline'}elseif($LiveQA){'LiveQA'}else{'Current'}
$fixtures=if($LiveQA){'live'}else{'frozen'}
$work=Join-Path $base $flavor
New-Item -ItemType Directory -Force $work, "$base/Temp" | Out-Null
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$base/Dotnet"
$env:NUGET_PACKAGES="$base/Packages"
$env:DOTNET_PROCESSOR_COUNT='2'
$env:TEMP=$env:TMP=$env:TMPDIR="$base/Temp"
if (!$Assembly) {
    $Assembly=if($Baseline){"$work/Assembly-CSharp.dll"}else{"$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll"}
}
if($Baseline -and (Get-FileHash -LiteralPath $Assembly).Hash -ne 'B4A18AFBFAE227AD51C110CFDEBDA869E95E4E3CCBCF6579F1C068FD75AA980F'){throw 'Expected the frozen pre-change Unity assembly'}
if((Resolve-Path -LiteralPath $Assembly).Path -ne [IO.Path]::GetFullPath("$work/Assembly-CSharp.dll")){
    Copy-Item -LiteralPath $Assembly -Destination "$work/Assembly-CSharp.dll" -Force
}
Copy-Item -LiteralPath "$PSScriptRoot/../../Chapter10/PlayerReview/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Routes.cs" -Destination "$work/Routes.cs" -Force
(Get-Item -LiteralPath "$work/Routes.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work $fixtures
if ($LASTEXITCODE) { exit $LASTEXITCODE }
