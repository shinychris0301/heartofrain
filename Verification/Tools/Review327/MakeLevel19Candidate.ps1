$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L019.json'
$destination = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level19_GhostEmerald327.json'
$prior = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($prior.globalLevel -ne 19 -or $prior.columns -ne 9 -or $prior.rows -ne 11) { throw 'Unexpected Level 19 baseline' }
$cells = @(); $spawns = @(); $boxes = @(); $pillars = @(); $tiles = @()
for ($y=0; $y -lt 11; $y++) {
    for ($x=0; $x -lt 9; $x++) {
        if ($y -eq 0 -and ($x % 2) -eq 1) { continue }
        $cells += [ordered]@{x=$x;y=$y}
    }
}
for ($x=0; $x -lt 9; $x++) { $spawns += [ordered]@{x=$x;y=10} }
for ($x=0; $x -lt 9; $x++) { $boxes += [ordered]@{x=$x;y=7;family='ghostbox';hp=1} }
for ($y=1; $y -le 6; $y++) {
    foreach ($x in @(1,3,5,7)) { $boxes += [ordered]@{x=$x;y=$y;family='ghostbox';hp=1} }
}
foreach ($x in @(0,2,4,6,8)) { $pillars += [ordered]@{x=$x;y=0;family='emerald';hp=7;color=6} }
# Screenshot-transcribed ordinary gem colors, top to bottom. The gray-to-green
# pillar phase remains unverified, so this is a review candidate only.
$rows = @(
    @(5,4,4,5,1,2,5,5,4),
    @(5,4,2,1,4,1,2,1,2),
    @(2,2,4,1,1,5,2,2,4)
)
for ($row=0; $row -lt 3; $row++) {
    for ($x=0; $x -lt 9; $x++) { $tiles += [ordered]@{x=$x;y=10-$row;color=$rows[$row][$x]} }
}
if ($cells.Count -ne 95 -or $boxes.Count -ne 33 -or $pillars.Count -ne 5 -or $tiles.Count -ne 27) { throw 'Reference opening counts changed' }
$candidate = [ordered]@{
    schemaVersion=4;revision='Review327 isolated Level 19 Ghost and Emerald study candidate'
    id='C01_L019';chapter=1;levelInChapter=19;globalLevel=19
    name=$prior.name;storyBeat=$prior.storyBeat
    columns=9;rows=11;coordinateSystem='bottom_left_y_up'
    movesProposal=29;tileSeed=36019;activeColors=@(1,2,4,5)
    refillBelowFixedObstacles=$true
    activeCells=$cells;spawnPoints=$spawns;deliveryExits=@();coveredFloorCells=@()
    initialTiles=$tiles;obstacles=@($boxes)+@($pillars)
    goals=@([ordered]@{family='ghost';count=30},[ordered]@{family='emerald';count=5})
}
[System.IO.File]::WriteAllText($destination,($candidate | ConvertTo-Json -Depth 15)+"`n",[System.Text.UTF8Encoding]::new($false))
Write-Output "Review-only candidate: $destination"
