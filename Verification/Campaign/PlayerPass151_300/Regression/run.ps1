param(
    [ValidateSet('audit','repair','frontier','verify')] [string]$Mode = 'verify',
    [string[]]$Names = @(),
    [int]$Milliseconds = 3000,
    [int]$Workers = 6,
    [string]$Work = 'F:/HOTR_BuildTemp/PlayerPass151_300/OrbRocketRegression',
    [string]$Project = 'F:/HOTR_BuildTemp/Chapter6ReelRoutes/Model',
    [switch]$UsePublished
)
$ErrorActionPreference = 'Stop'
foreach ($directory in $Work,$Project) {
    if ([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($directory)) -ne 'F:\') { throw 'Keep verification and Unity workspaces on F:' }
}
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$campaign = (Resolve-Path "$PSScriptRoot/../..").Path
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $_.CommandLine -and $_.CommandLine.Replace('\','/').Contains($Project.Replace('\','/'))
}) { throw "Unity is using $Project" }
New-Item -ItemType Directory -Force "$Work/Original","$Work/Temp","$Project/Packages","$Project/ProjectSettings","$Project/Assets/Review/Editor" | Out-Null
$original = "$Work/Original"
Copy-Item "$campaign/Chapter4/Replays/Level*.json","$campaign/Chapter5/Replays/Level*.json" $original
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($archive in 'Levels151_250Playtest/Chapter5RetryReplays.zip','Chapter6/StandardReplays.zip','Chapter6/RetryReplays.zip') {
    $zip = [IO.Compression.ZipFile]::OpenRead("$campaign/$archive")
    try {
        foreach ($entry in $zip.Entries | Where-Object { $_.Name -match '^Level\d+(-\d+)?\.json$' }) {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,"$original/$($entry.Name)",$true)
        }
    } finally { $zip.Dispose() }
}
foreach ($number in 249,250) {
    $receipt = Get-Content "$campaign/Release408/Chapter5Android/L$number.json" -Raw | ConvertFrom-Json
    $standard = Get-Content "$original/Level$number.json" -Raw | ConvertFrom-Json
    $moves = @($receipt.inputs | ForEach-Object {
        $grid = $_.grid
        [ordered]@{kind=$_.kind;ax=$grid[0];ay=$grid[1];bx=if($grid.Count -eq 4){$grid[2]}else{$grid[0]};by=if($grid.Count -eq 4){$grid[3]}else{$grid[1]}}
    })
    $seed = [long]$receipt.seed
    if ($seed -gt [int]::MaxValue) { $seed -= 4294967296 }
    [ordered]@{level=$number;seed=$seed;budget=$standard.budget;expectedStatus='Won';actions=$moves} |
        ConvertTo-Json -Depth 6 | Set-Content "$original/Android$number.json" -Encoding UTF8
}
if (@(Get-ChildItem "$original/Level*.json").Count -ne 450) { throw 'Expected 450 campaign inputs' }
if ($Mode -eq 'repair') {
    foreach ($archive in 'Levels151_250Playtest/ForwardInputs.zip','Chapter6/PlayerReview/ConfiguredTrials.zip') {
        $zip = [IO.Compression.ZipFile]::OpenRead("$campaign/$archive")
        try {
            foreach ($entry in $zip.Entries | Where-Object { $_.Name -match '^Level\d+\.json$' }) {
                $directory = Split-Path -Parent "$Work/Alternates/$($entry.FullName)"
                New-Item -ItemType Directory -Force $directory | Out-Null
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,"$directory/$($entry.Name)",$true)
            }
        } finally { $zip.Dispose() }
    }
}
if ($UsePublished) {
    New-Item -ItemType Directory -Force "$Work/Current" | Out-Null
    Expand-Archive -LiteralPath "$PSScriptRoot/CurrentRoutes.zip" -DestinationPath "$Work/Current" -Force
}
& robocopy "$root/Unity/Assets" "$Project/Assets" '*.cs' '*.cs.meta' '*.asmdef' '*.asmdef.meta' '*.asmref' '*.asmref.meta' '*.rsp' '*.dll' /S /XD 'StreamingAssets' /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Unity sources failed to stage ($LASTEXITCODE)" }
Copy-Item "$root/Unity/ProjectSettings/ProjectVersion.txt" "$Project/ProjectSettings/"
Copy-Item "$root/Unity/Packages/*.json" "$Project/Packages/"
$game = "$Project/Assets/HeartOfTheRain"
New-Item -ItemType Directory -Force "$game/M47/Data/Levels" | Out-Null
Copy-Item "$root/Unity/Assets/HeartOfTheRain/M47/Data/Levels/C0[456]_L*.json*" "$game/M47/Data/Levels/"
foreach ($resource in 'App/PreLevel/PreLevelAssets.asset','M48/M48GameplayUIAssets.asset','M48/M48Chapter01Boards.asset') {
    Copy-Item -LiteralPath "$root/Unity/Assets/HeartOfTheRain/$resource","$root/Unity/Assets/HeartOfTheRain/$resource.meta" (Split-Path -Parent "$game/$resource")
}
Copy-Item "$campaign/Chapter4/PlayerReview/ChapterFourPlayerProbe.cs" "$Project/Assets/Review/"
Copy-Item "$campaign/Chapter6/PlayerReview/ChapterSixForwardPlayer.cs","$campaign/Chapter6/PlayerReview/VisibleGoalStrategy.cs" "$Project/Assets/Review/Editor/"
Copy-Item "$PSScriptRoot/OrbRocketRouteReview.cs","$PSScriptRoot/OrbRocketFrontier.cs" "$game/Verification/Editor/"
$env:HOTR_ROUTE_IMPACT = $Work
$env:HOTR_ROUTE_IMPACT_MODE = $Mode
$env:HOTR_ROUTE_IMPACT_SELECTED = $Names -join ','
$env:HOTR_ROUTE_IMPACT_MS = $Milliseconds
$env:HOTR_ROUTE_IMPACT_WORKERS = $Workers
$env:HOTR_FORWARD_GOAL_AWARE = '1'
$env:HOTR_PLAYTEST_SOURCE_ROOT = $root
$env:HOTR_CURRENT_CAMPAIGN_REPLAYS = "$Work/Current"
$env:TEMP = "$Work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$log = "$Work/$Mode-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmss')).log"
Write-Output $log
$entry = if ($Mode -eq 'frontier') { 'HeartOfTheRain.Verification.OrbRocketFrontier.Run' } else { 'HeartOfTheRain.Verification.OrbRocketRouteReview.Run' }
$process = Start-Process $editor -WindowStyle Hidden -PassThru -Wait -ArgumentList '-batchmode','-nographics','-projectPath',$Project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache','-logFile',$log,'-executeMethod',$entry
exit $process.ExitCode
