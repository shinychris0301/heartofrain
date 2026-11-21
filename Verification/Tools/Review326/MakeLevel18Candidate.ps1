$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L018.json'
$destination = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level18_GhostViolet326.json'
$prior = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($prior.globalLevel -ne 18 -or $prior.columns -ne 9 -or $prior.rows -ne 11) { throw 'Unexpected Level 18 baseline' }
$cells = @(); $spawns = @(); $violets = @(); $boxes = @(); $tiles = @()
for ($y = 0; $y -lt 11; $y++) {
    $width = if ($y -ge 6) { 9 } else { 5 }
    for ($x = 0; $x -lt $width; $x++) { $cells += [ordered]@{x=$x;y=$y} }
}
for ($x = 0; $x -lt 9; $x++) { $spawns += [ordered]@{x=$x;y=10} }
for ($y = 2; $y -lt 11; $y++) {
    for ($x = 0; $x -lt 5; $x++) { $violets += [ordered]@{x=$x;y=$y;family='violet';hp=1} }
}
for ($y = 6; $y -lt 11; $y++) {
    for ($x = 5; $x -lt 9; $x++) { $boxes += [ordered]@{x=$x;y=$y;family='ghostbox';hp=1} }
}
# The retained reference screenshot shows only these two ordinary tile rows.
$bottom = @(5,5,4,1,5)
$second = @(4,4,5,5,1)
for ($x = 0; $x -lt 5; $x++) {
    $tiles += [ordered]@{x=$x;y=0;color=$bottom[$x]}
    $tiles += [ordered]@{x=$x;y=1;color=$second[$x]}
}
if ($cells.Count -ne 75 -or $violets.Count -ne 45 -or $boxes.Count -ne 20 -or $tiles.Count -ne 10) { throw 'Opening counts differ from reference' }
$candidate = [ordered]@{
    schemaVersion=4;revision='Review326 local Level 18 Ghost and Violet candidate'
    id='C01_L018';chapter=1;levelInChapter=18;globalLevel=18
    name=$prior.name;storyBeat=$prior.storyBeat
    columns=9;rows=11;coordinateSystem='bottom_left_y_up'
    movesProposal=30;tileSeed=36018;activeColors=@(1,2,4,5)
    refillBelowFixedObstacles=$true
    activeCells=$cells;spawnPoints=$spawns;deliveryExits=@();coveredFloorCells=@()
    initialTiles=$tiles;obstacles=@($violets)+@($boxes)
    goals=@([ordered]@{family='ghost';count=35},[ordered]@{family='violet';count=45})
}
$json = $candidate | ConvertTo-Json -Depth 15
[System.IO.File]::WriteAllText($destination,$json+"`n",[System.Text.UTF8Encoding]::new($false))
Write-Output "Candidate: $destination"
Write-Output "Old SHA-256: $((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant())"
Write-Output "New SHA-256: $((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash.ToLowerInvariant())"
