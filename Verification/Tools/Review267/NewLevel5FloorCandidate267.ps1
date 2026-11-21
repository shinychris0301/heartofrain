param(
    [string]$Output = 'E:\Projects\Heart_of_the_Rain\Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L005_FloorCandidate_R1.json'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The observed 59-cell diamond and guided square are reproducible evidence.
# Other tile colors are original authored choices; this is not a tile-for-tile
# recreation of the reference game's board.
$rows = @(
    'Y', 'YGY', 'BGGBB', 'BBRRYBY', 'GGRYRYRGB', 'YRGBBRGYG',
    'YGBGRRBBY', 'RYYBGRG', 'RYYRB', 'GRY', 'B'
)
$colors = @{ R = 1; Y = 2; G = 4; B = 5 }
$active = [System.Collections.Generic.List[object]]::new()
$tiles = [System.Collections.Generic.List[object]]::new()
$spawns = [System.Collections.Generic.List[object]]::new()
for ($top = 0; $top -lt $rows.Count; $top++) {
    $text = $rows[$top]
    $start = [int][math]::Floor((9 - $text.Length) / 2)
    for ($i = 0; $i -lt $text.Length; $i++) {
        $x = $start + $i
        $y = 10 - $top
        $active.Add([ordered]@{ x = $x; y = $y })
        $tiles.Add([ordered]@{ x = $x; y = $y; color = $colors[[string]$text[$i]] })
    }
}
for ($x = 0; $x -lt 9; $x++) {
    $highest = -1
    foreach ($cell in $active) {
        if ($cell['x'] -eq $x -and $cell['y'] -gt $highest) { $highest = $cell['y'] }
    }
    $spawns.Add([ordered]@{ x = $x; y = $highest })
}
$candidate = [ordered]@{
    schemaVersion = 4
    revision = 'Isolated Level 5 covered-floor candidate R1; not active'
    id = 'C01_L005_FLOOR_CANDIDATE_R1'
    chapter = 1
    levelInChapter = 5
    globalLevel = 5
    name = 'Well Approach'
    columns = 9
    rows = 11
    coordinateSystem = 'bottom_left_y_up'
    movesProposal = 25
    tileSeed = 4
    activeColors = @(1, 2, 4, 5)
    activeCells = $active.ToArray()
    spawnPoints = $spawns.ToArray()
    initialTiles = $tiles.ToArray()
    obstacles = @()
    coveredFloorCells = @([ordered]@{ x = 4; y = 4 })
    goals = @([ordered]@{ family = 'floor'; count = 58 })
    introductionTitle = 'Spread the rain seal'
    introductionInstruction = 'Match on the marked floor to spread the rain seal.'
    observation = [ordered]@{
        scope = 'Reference-observed geometry, move budget, floor seed and guided 2x2 square; other tile colors are original candidates.'
        reference = 'Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L005.json'
        firstAction = 'swap (4,6) with (4,5); expect 25/58 to 24/55 and a seeker'
        limitation = 'Lucky Snitch behavior, later refill and exact visual parity remain unverified.'
    }
}
if ($active.Count -ne 59 -or $tiles.Count -ne 59 -or $spawns.Count -ne 9) {
    throw 'Level 5 candidate geometry count mismatch.'
}
$json = $candidate | ConvertTo-Json -Depth 20
[System.IO.File]::WriteAllText($Output, $json + "`n", [System.Text.UTF8Encoding]::new($false))
Write-Output "Wrote $Output with $($active.Count) cells."
