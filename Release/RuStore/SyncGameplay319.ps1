param([switch]$Apply)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$source = Join-Path $repo 'Unity\Assets\HeartOfTheRain'
$target = 'E:\HOTR_BuildTemp\Release319\Game\Assets\HeartOfTheRain'
if (-not $source.StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase) -or
    -not $target.StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $target -PathType Container)) {
    throw 'The E: release clone must exist before synchronization.'
}

$files = [Collections.Generic.List[string]]::new()
foreach ($folder in @('M46\Runtime','M47\Runtime','M48\Runtime')) {
    Get-ChildItem -LiteralPath (Join-Path $source $folder) -Filter '*.cs' -File |
        ForEach-Object { $files.Add((Join-Path $folder $_.Name)) }
}
for ($level = 1; $level -le 15; $level++) {
    $files.Add(('M47\Data\Levels\C01_L{0:D3}.json' -f $level))
}
$files.AddRange([string[]]@(
    'M48\M48Chapter01Boards.asset',
    'M48\M48GameplayUIAssets.asset',
    'M48\Resources\HOTR_Playtests\Campaign_Replays.json',
    'App\Localization\Runtime\LocaleCatalog.cs',
    'App\PreLevel\PreLevelAssets.asset',
    'App\PreLevel\Runtime\HomeLevelFlow.cs',
    'App\PreLevel\Runtime\ObstacleIntroductionRules.cs',
    'App\PreLevel\Runtime\PreLevelLayout.cs',
    'App\Profile\Runtime\VersionedLevel117.cs',
    'App\RuStore\Runtime\RuStoreBackendClient.cs',
    'App\ServerGameplay\Runtime\HomeServerLevelFlow.cs',
    'App\ServerGameplay\Runtime\ServerGameTransactions.cs',
    'Verification\Editor\Campaign277Verification.cs',
    'Verification\Editor\PreLevelGoalArt318Verification.cs',
    'Verification\Editor\VersionedLevel117Verification.cs',
    'Gameplay\Art\RevisionR2\Resources\HOTR_GameplayR2\Obstacles\Obstacle_CoveredFloor_RainSeal_R1.png',
    'Gameplay\Art\RevisionR2\Resources\HOTR_GameplayR2\Obstacles\Obstacle_VioletBell_R1.png'
))

$directories = [Collections.Generic.List[string]]::new()
$directories.AddRange([string[]]@('Gameplay\Art\Review280','Gameplay\Art\Review281'))
foreach ($number in @(245,249,251,265,267,268,277,278,280,281,282,283,292)) {
    $directories.Add("Resources\HOTR_LegacyLevels$number")
}
foreach ($directory in $directories) {
    $root = Join-Path $source $directory
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw "Missing source directory: $directory" }
    Get-ChildItem -LiteralPath $root -File -Recurse | ForEach-Object {
        $files.Add($_.FullName.Substring($source.Length+1))
    }
    $files.Add("$directory.meta")
}

$expanded = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($relative in $files) {
    [void]$expanded.Add($relative)
    $meta = "$relative.meta"
    if (Test-Path -LiteralPath (Join-Path $source $meta) -PathType Leaf) { [void]$expanded.Add($meta) }
}
$rows = [Collections.Generic.List[object]]::new()
foreach ($relative in ($expanded | Sort-Object)) {
    $from = Join-Path $source $relative
    $to = Join-Path $target $relative
    if (-not (Test-Path -LiteralPath $from -PathType Leaf)) { throw "Missing source file: $relative" }
    $digest = (Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash.ToLowerInvariant()
    $same = (Test-Path -LiteralPath $to -PathType Leaf) -and
        ((Get-FileHash -LiteralPath $to -Algorithm SHA256).Hash.ToLowerInvariant() -eq $digest)
    if ($Apply -and -not $same) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $to) -Force | Out-Null
        Copy-Item -LiteralPath $from -Destination $to -Force
        if ((Get-FileHash -LiteralPath $to -Algorithm SHA256).Hash.ToLowerInvariant() -ne $digest) {
            throw "Copy hash mismatch: $relative"
        }
    }
    $rows.Add([ordered]@{path=$relative.Replace('\','/');sha256=$digest;alreadySynced=[bool]$same})
}
$receipt = [ordered]@{status='PASS_GAMEPLAY319_SOURCE_SYNC';apply=[bool]$Apply;fileCount=$rows.Count;
    changedCount=@($rows | Where-Object { -not $_.alreadySynced }).Count;files=$rows}
if ($Apply) {
    $out = Join-Path $repo 'Verification\Evidence\Review319\SourceSync.json'
    New-Item -ItemType Directory -Path (Split-Path -Parent $out) -Force | Out-Null
    $receipt | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $out -Encoding UTF8
}
Write-Output "SYNC PASS: $($rows.Count) reviewed files; $($receipt.changedCount) differences; apply=$([bool]$Apply)."

