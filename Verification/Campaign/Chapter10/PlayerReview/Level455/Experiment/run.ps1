param([switch]$Rebuild,[switch]$TimingOnly)
$env:PYTHONDONTWRITEBYTECODE="1"
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../../../..").Path
$base=Join-Path $root '.verification-cache/PlayerReview451_500/L455Analysis/Spatial'
if($Rebuild -or !(Test-Path -LiteralPath "$base/Assembly-CSharp.dll")){
    & "$root/.venv/Scripts/python.exe" -B "$PSScriptRoot/compile_variant.py" --split
    if($LASTEXITCODE){exit $LASTEXITCODE}
    Copy-Item -LiteralPath "$base/Assembly-CSharp.dll" -Destination "$base/Split.dll" -Force
    & "$root/.venv/Scripts/python.exe" -B "$PSScriptRoot/compile_variant.py"
    if($LASTEXITCODE){exit $LASTEXITCODE}
}
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'
$env:DOTNET_CLI_HOME="$base/Dotnet"
$env:NUGET_PACKAGES="$base/Packages"
$env:DOTNET_PROCESSOR_COUNT='1'
$env:TEMP=$env:TMP=$env:TMPDIR="$base/Temp"
foreach ($path in 'Routes','Split','../Payload/Payload','../Row/Row455','../../Player','Timing') {
    if($TimingOnly -and $path -ne 'Timing'){continue}
    $source=(Split-Path -Leaf $path)
    $work=Join-Path $base $source
    if($source -eq 'Split'){ $path='../Payload/Payload'; $source='Payload' }
    New-Item -ItemType Directory -Force $work | Out-Null
    Copy-Item -LiteralPath "$base/Assembly-CSharp.dll" -Destination $work -Force
    if((Split-Path -Leaf $work) -eq 'Split'){Copy-Item -LiteralPath "$base/Split.dll" -Destination "$work/Assembly-CSharp.dll" -Force}
    Copy-Item -LiteralPath "$PSScriptRoot/../../Study.csproj.template" -Destination "$work/Study.csproj" -Force
    Copy-Item -LiteralPath "$PSScriptRoot/$path.cs" -Destination $work -Force
    if($source -eq 'Row455'){
        # Reach the local four-move checkpoint with the same gestures.
        # The changed intermediate pin lists have different fingerprints.
        $file="$work/Row455.cs"
        $data=[IO.File]::ReadAllText($file)
        $data=$data.Replace('Check(CampaignReplayRules.Apply(board,move,out _,out string message),message);','Check((move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by)).accepted,"Before row test");')
        [IO.File]::WriteAllText($file,$data)
    }
    (Get-Item -LiteralPath "$work/$source.cs").LastWriteTimeUtc = [DateTime]::UtcNow
    dotnet run --project "$work/Study.csproj" --configuration Release --artifacts-path "$work/Build" -- $root $work 90 '455,465,470,480,490,495' 0 1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
