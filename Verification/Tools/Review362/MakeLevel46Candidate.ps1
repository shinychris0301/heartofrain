$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L046.json'
$target = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level46_EmeraldCabinet362.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($level.globalLevel -ne 46 -or $level.columns -ne 9 -or $level.rows -ne 9) { throw 'Unexpected active Level 46 draft' }
$level.schemaVersion = 5
$level.revision = 'Review362 reference-informed Level 46 emerald/cabinet candidate; not active'
$level.name = 'Lantern Vault'
$level.rows = 10
$level.movesProposal = 24
$level.activeCells = @(foreach ($y in 0..9) { foreach ($x in 0..8) { [ordered]@{x=$x;y=$y} } })
$obstacles = @([ordered]@{x=2;y=0;family='emerald';hp=10},[ordered]@{x=5;y=0;family='emerald';hp=10})
foreach ($y in @(0,2,4)) { foreach ($x in @(0,3,6)) { $obstacles += [ordered]@{x=$x;y=$y;family='cabinet';hp=5} } }
$level.obstacles = $obstacles
$level.initialPowerUps = @(
    [ordered]@{x=7;y=9;kind=11},[ordered]@{x=4;y=8;kind=16},
    [ordered]@{x=6;y=8;kind=11},[ordered]@{x=0;y=7;kind=16},
    [ordered]@{x=0;y=6;kind=11}
)
$occupied=@{}
foreach($y in 0..9){foreach($x in @(2,5)){$occupied["$x,$y"]=$true}}
foreach($y in @(0,2,4)){foreach($x in @(0,3,6)){foreach($yy in $y..($y+1)){foreach($xx in $x..($x+1)){$occupied["$xx,$yy"]=$true}}}}
foreach($p in $level.initialPowerUps){$occupied["$($p.x),$($p.y)"]=$true}
$level.initialTiles=@(foreach($y in 0..9){foreach($x in 0..8){if(-not $occupied.ContainsKey("$x,$y")){[ordered]@{x=$x;y=$y;color=[int](($x+3*$y)%4)}}}})
$level.activeColors=@(0,1,2,3)
$level.tileSeed=362046
$level.spawnPoints=@(foreach($x in 0..8){[ordered]@{x=$x;y=9}})
$level.deliveryExits=@()
$level.deliveryRoutes=@()
$level.mossRegrowth.enabled=$false
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level | Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @() -Force
$level | Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level | Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals=@([ordered]@{family='rainlight';count=36},[ordered]@{family='emerald';count=2})
$level.familiesPresent=@('cabinet','emerald')
$level.introducedFamilies=@()
$level.targetTypeCount=2
$level.targetTypeLimit=3
$level.obstaclePlacement='Nine 2x2 lantern cabinets in three banks; two ten-section Emerald bars; five opening Seekers.'
$level.cellOccupancy='90 active cells; native eight-column full board extended with one ninth-column gem lane.'
$level.difficultyIntent='Reference-informed opening only; model, Android and human difficulty pending.'
$level.lesson='Use the opening powers to break the two Emerald bars and clear lantern cabinets.'
$level.validation='Candidate only. Retained opening shows 24 moves, 36 bulbs and two Emerald bars; native full-route mechanics remain unreconciled.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; native first combo and human difficulty need review'}
$level.metrics=[ordered]@{activeCells=90;occupiedObstacleCells=56;coveragePercent=62.22;targetTypes=2;goalUnits=38}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
