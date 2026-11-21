$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L042.json'
$out = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level42_EggCrate358.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($level.globalLevel -ne 42 -or $level.columns -ne 9) { throw 'Unexpected Level 42 baseline' }
$level.schemaVersion = 5
$level.revision = 'Review358 reference-informed Level 42 egg/crate candidate; not active'
$level.name = 'Rainstone Banks'
$level.rows = 10
$level.movesProposal = 16
$level.activeCells = @(foreach ($y in 0..9) { foreach ($x in 0..8) { [ordered]@{x=$x;y=$y} } })
$level.obstacles = @(
    foreach ($y in 0..9) {
        foreach ($x in 0..3) { [ordered]@{x=$x;y=$y;family='egg';hp=1;color=-1} }
        foreach ($x in 5..8) { [ordered]@{x=$x;y=$y;family='crate';hp=2;color=-1} }
    }
)
# Native retained opening: eggs in four left columns, crates in four right
# columns, and selected Orb/TNT/horizontal Rocket atop the center column.
$centerColors = @(1,3,3,1,3,1,1)
$level.initialTiles = @(foreach ($y in 0..6) { [ordered]@{x=4;y=$y;color=$centerColors[$y]} })
$level.initialPowerUps = @(
    [ordered]@{x=4;y=9;kind=7},
    [ordered]@{x=4;y=8;kind=21},
    [ordered]@{x=4;y=7;kind=4}
)
$level.activeColors = @(0,1,2,3)
$level.tileSeed = 358042
$level.spawnPoints = @(foreach ($x in 0..8) { [ordered]@{x=$x;y=9} })
$level.deliveryExits = @()
$level.deliveryRoutes = @()
$level.mossRegrowth.enabled = $false
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.goals = @([ordered]@{family='egg';count=40},[ordered]@{family='crate';count=40})
$level.familiesPresent = @('egg','crate')
$level.introducedFamilies = @()
$level.targetTypeCount = 2
$level.targetTypeLimit = 3
$level.obstaclePlacement = 'Retained full 9x10 opening: four egg columns, center power/gem column, four crate columns.'
$level.cellOccupancy = 'Full 9x10 board; one obstacle, power or gem per cell.'
$level.difficultyIntent = 'Reference-informed geometry; model, device and human difficulty pending.'
$level.lesson = 'Combine the opening powers to break through both obstacle banks.'
$level.validation = 'Candidate only; native first Orb/TNT move clears 23 eggs and 19 crates, not yet reproduced.'
$level.balancePass = [ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; no exact reference rule claim'}
$level.metrics = [ordered]@{activeCells=90;occupiedObstacleCells=80;coveragePercent=88.89;targetTypes=2;damageUnits=120;goalUnits=80}
[IO.File]::WriteAllText($out, ($level | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
