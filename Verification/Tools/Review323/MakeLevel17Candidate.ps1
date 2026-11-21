$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$path = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level17_GhostRam323.json'
$cells = @()
$spawns = @()
for ($y = 0; $y -lt 10; $y++) {
    for ($x = 0; $x -lt 9; $x++) { $cells += [ordered]@{ x=$x; y=$y } }
}
for ($x = 0; $x -lt 9; $x++) { $spawns += [ordered]@{ x=$x; y=9 } }
$ghosts = @()
foreach ($row in @(@(0,4,4),@(1,3,5),@(2,2,6),@(3,1,7),@(4,2,6),@(5,3,5),@(6,4,4))) {
    for ($x = $row[1]; $x -le $row[2]; $x++) {
        $ghosts += [ordered]@{ x=$x; y=$row[0]; family='ghostbox'; hp=1 }
    }
}
$crates = @()
for ($x = 0; $x -lt 9; $x++) { $crates += [ordered]@{ x=$x; y=7; family='crate'; hp=1 } }
foreach ($row in @(@(3,@(0,8)),@(2,@(0,1,7,8)),@(1,@(0,1,2,6,7,8)),@(0,@(0,1,2,3,5,6,7,8)))) {
    foreach ($x in $row[1]) { $crates += [ordered]@{ x=$x; y=$row[0]; family='crate'; hp=1 } }
}
$topColors = @(1,1,4,1,5,5,4,1,4)
$secondColors = @(4,4,5,2,5,1,1,4,5)
$gems = @()
for ($x = 0; $x -lt 9; $x++) {
    $gems += [ordered]@{ x=$x; y=8; color=$secondColors[$x] }
    $gems += [ordered]@{ x=$x; y=9; color=$topColors[$x] }
}
if ($ghosts.Count -ne 25 -or $crates.Count -ne 29 -or $gems.Count -ne 18) { throw 'Level 17 opening counts differ from the observed reference' }
$level = [ordered]@{
    schemaVersion=4; revision='Review323 local Ghost Box and free Ram candidate'
    id='C01_L017'; chapter=1; levelInChapter=17; globalLevel=17
    name='Courtyard Banks'; storyBeat='Open the spirit channel'
    columns=9; rows=10; coordinateSystem='bottom_left_y_up'
    movesProposal=30; tileSeed=36002; activeColors=@(1,2,4,5)
    anchoredCrates=$true; freeOpeningRam=$true; freeOpeningRamRow=7; refillBelowFixedObstacles=$true
    activeCells=$cells; spawnPoints=$spawns; deliveryExits=@(); coveredFloorCells=@()
    initialTiles=$gems; obstacles=@($crates)+@($ghosts)
    goals=@([ordered]@{family='crate';count=29},[ordered]@{family='ghost';count=36})
    introductionTitle='Open the channel'
    introductionInstruction='A free Channel Ram clears the top row of crates. Then release the water spirits.'
}
$json = $level | ConvertTo-Json -Depth 15
[System.IO.File]::WriteAllText($path,$json + "`n",[System.Text.UTF8Encoding]::new($false))
Write-Output "Level 17 candidate: $path"
