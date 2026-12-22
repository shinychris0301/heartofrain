param([string]$Assembly = '', [switch]$Baseline, [switch]$CheckMatch)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../../../..").Path
$work = Join-Path $root '.verification-cache/PlayerReview451_500/Level455Row'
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
if ($Baseline -and !$Assembly) { $Assembly = "$root/.verification-cache/PlayerReview451_500/Level455Tracks/Before-Assembly-CSharp.dll" }
if (-not $Assembly) {
    $Assembly = "$root/Unity/Library/ScriptAssemblies/Assembly-CSharp.dll"
}
$hash=(Get-FileHash -LiteralPath $Assembly).Hash.ToLowerInvariant()
if ($Baseline -and $hash -ne "5db8f200048d8053dfe4b28ff47e5a094662f558a58d4f1ee10abd0b1d6e5119") {
    throw 'The archived baseline uses the pre-review script assembly.'
}
Copy-Item -LiteralPath $Assembly -Destination "$work/Assembly-CSharp.dll" -Force
Copy-Item -LiteralPath "$PSScriptRoot/../../Study.csproj.template" -Destination "$work/Study.csproj" -Force
Copy-Item -LiteralPath "$PSScriptRoot/Row455.cs" -Destination $work -Force
(Get-Item -LiteralPath "$work/Row455.cs").LastWriteTimeUtc = [DateTime]::UtcNow
dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$target = if ($Baseline) { 'BeforeRow455.json' } else { 'Row455.json' }
Copy-Item -LiteralPath "$work/Row455.json" -Destination "$PSScriptRoot/$target" -Force

$receipt = Get-Content -LiteralPath "$work/Row455.json" -Raw | ConvertFrom-Json
$cases = @{}
foreach ($test in $receipt.cases) { $cases[$test.mode] = $test }
$record = $cases['observedRefillRow5']
if (!$record.sameRefill -or $record.shots -ne 2 -or ($record.steps | Where-Object { $_.kind -eq 'match' })) {
    throw 'Observed row 5 reconstruction does not isolate the two Rockets'
}
if ($CheckMatch) {
    if ($record.remaining -ne 2 -or $record.unrolled -or $cases['singleRow5'].remaining -ne 2) {
        throw 'A row 5 sweep dislodged a pin on row 9'
    }
    if ($cases['singleRow9'].steps[0].after -ne 1 -or $cases['pairRow9'].steps[1].after -ne 0 -or
        !$cases['pairRow9'].unrolled -or !$cases['finalPinRow9'].unrolled) {
        throw 'Control shots on row 9 failed'
    }
}
