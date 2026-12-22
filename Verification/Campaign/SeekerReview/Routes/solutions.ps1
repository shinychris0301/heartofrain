param([switch]$VerifyOnly,[switch]$Baseline,[switch]$Retries,[string]$Levels='all',[int]$Milliseconds=2500,[int]$Workers=2,[string]$Prior="")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$base=Join-Path $root '.verification-cache/SeekerReview/Routes'
if([IO.Path]::GetPathRoot($base) -ne 'F:\'){throw 'Use F: for verification workspace'}
$flavor=if($Baseline){'Baseline'}else{'Current'}
$work="$base/Search-$flavor"
New-Item -ItemType Directory -Force $work, "$base/Temp" | Out-Null
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$base/Dotnet"
$env:NUGET_PACKAGES="$base/Packages"
$env:DOTNET_PROCESSOR_COUNT=[string]$Workers
$env:TEMP=$env:TMP=$env:TMPDIR="$base/Temp"
if($VerifyOnly -and !$Prior){throw 'Use -Prior to point at extracted routes'}
foreach($file in 'Assembly-CSharp.dll','Inputs.json','ActiveQA.json') {
    Copy-Item -LiteralPath "$base/$flavor/$file" -Destination $work -Force
}
Copy-Item -LiteralPath "$PSScriptRoot/../../Chapter10/PlayerReview/Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Solutions.cs" -Destination $work -Force
# Retain the Editor's search implementation verbatim. Exclude its Editor I/O and menus.
$source=[IO.File]::ReadAllText("$root/Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoReferenceSolver.cs")
$start=$source.IndexOf('namespace HeartOfTheRain.Verification')
$rootGetter=$source.IndexOf('static string Root =>')
$firstMethod=$source.IndexOf('static ReplayMove Swap(')
$verify=$source.IndexOf('static bool Verify(')
if(!($verify -gt $firstMethod -and $firstMethod -gt $rootGetter -and $rootGetter -gt $start -and $start -gt 0)){throw 'Unexpected solver layout'}
$imports='using System.Diagnostics;using System.Globalization;using HeartOfTheRain.M46;using HeartOfTheRain.M48;'
$body=$source.Substring($start,$rootGetter-$start)+$source.Substring($firstMethod,$verify-$firstMethod)
[IO.File]::WriteAllText("$work/Beam.cs","#pragma warning disable CS0649`n"+$imports+"`n"+$body+"} }")
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work $Milliseconds $Workers $Levels $Retries.IsPresent $VerifyOnly.IsPresent "$Prior"
exit $LASTEXITCODE
