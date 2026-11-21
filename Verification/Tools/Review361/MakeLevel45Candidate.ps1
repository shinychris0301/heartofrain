$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L045.json'
$target = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level45_EggLaserFloor361.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($level.globalLevel -ne 45 -or $level.columns -ne 9 -or $level.rows -ne 9) { throw 'Unexpected Level 45 baseline' }
$level.schemaVersion = 5
$level.revision = 'Review361 reference-informed Level 45 egg/laser/floor candidate; not active'
$level.name = 'Rainstone Vault'
$level.rows = 11
$level.movesProposal = 20
# The retained native opening has eight columns and 83 cells. Two covered
# cells extend only its top corridor to a ninth column for this app's layout.
$level.activeCells = @(
    foreach ($y in 0..10) { foreach ($x in 1..7) { [ordered]@{x=$x;y=$y} } }
    foreach ($y in @(0,1,2,3,5,6)) { [ordered]@{x=0;y=$y} }
    foreach ($y in @(9,10)) { [ordered]@{x=8;y=$y} }
)
$level.obstacles = @(
    [ordered]@{x=0;y=2;family='laser';hp=3}
    [ordered]@{x=0;y=5;family='laser';hp=3}
    foreach ($y in 0..8) { foreach ($x in 1..7) { [ordered]@{x=$x;y=$y;family='egg';hp=1;color=-1} } }
)
$level.initialPowerUps = @(
    [ordered]@{x=4;y=10;kind=11}, [ordered]@{x=6;y=10;kind=16},
    [ordered]@{x=2;y=9;kind=11}, [ordered]@{x=5;y=9;kind=16},
    [ordered]@{x=6;y=9;kind=11}
)
$used = @{}; foreach ($p in $level.initialPowerUps) { $used["$($p.x),$($p.y)"]=$true }
$level.initialTiles = @(
    foreach ($y in @(9,10)) { foreach ($x in 1..8) {
        if (-not $used.ContainsKey("$x,$y")) { [ordered]@{x=$x;y=$y;color=[int](($x+2*$y)%4)} }
    } }
    [ordered]@{x=0;y=0;color=2}
    [ordered]@{x=0;y=1;color=3}
)
$level.activeColors = @(0,1,2,3)
$level.tileSeed = 361045
$level.spawnPoints = @([ordered]@{x=0;y=6}; foreach ($x in 1..8) { [ordered]@{x=$x;y=10} })
$level.deliveryExits = @()
$level.deliveryRoutes = @()
$level.mossRegrowth.enabled = $false
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level | Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @(
    [ordered]@{x=0;y=0}, [ordered]@{x=0;y=1},
    [ordered]@{x=8;y=9}, [ordered]@{x=8;y=10}
) -Force
$level | Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level | Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals = @([ordered]@{family='egg';count=63},[ordered]@{family='laser';count=2},[ordered]@{family='floor';count=81})
$level.familiesPresent = @('egg','laser')
$level.introducedFamilies = @()
$level.targetTypeCount = 3
$level.targetTypeLimit = 3
$level.obstaclePlacement = '63 eggs in seven central columns, two left-edge Laser Locks, five Seekers in the top corridor.'
$level.cellOccupancy = '85 active cells; original eight-column 83-cell opening with two covered ninth-column top cells.'
$level.difficultyIntent = 'Reference-informed opening only; model, Android and human difficulty pending.'
$level.lesson = 'Use the opening Seekers to open the egg bank, release both Laser Locks and spread the rainlight floor.'
$level.validation = 'Candidate only. The retained opening shows 20 moves, 63 eggs, two locks and 81 floor targets; native full-route mechanics are not reconciled.'
$level.balancePass = [ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; native opening geometry and first combo need review'}
$level.metrics = [ordered]@{activeCells=85;occupiedObstacleCells=67;coveragePercent=78.82;targetTypes=3;goalUnits=146}
[IO.File]::WriteAllText($target, ($level | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
