$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L043.json'
$out = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level43_EggViolet359.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($level.globalLevel -ne 43 -or $level.columns -ne 9) { throw 'Unexpected Level 43 baseline' }
$level.schemaVersion = 5
$level.revision = 'Review359 reference-informed Level 43 egg/violet candidate; not active'
$level.name = 'Violet Rainstone'
$level.rows = 11
$level.movesProposal = 16
$level.activeCells = @(foreach ($y in 0..10) { foreach ($x in 0..8) { [ordered]@{x=$x;y=$y} } })
$level.obstacles = @(
    foreach ($y in 3..10) {
        foreach ($x in 0..8) {
            if ($y -ge 7) { [ordered]@{x=$x;y=$y;family='egg';hp=1;color=-1} }
            else { [ordered]@{x=$x;y=$y;family='violet';hp=1;color=-1} }
        }
    }
)
$level.initialTiles = @(foreach ($y in 0..2) { foreach ($x in 0..8) {
    [ordered]@{x=$x;y=$y;color=[int](($x + 2*$y + [math]::Floor($x/3)) % 4)}
} })
$level.initialPowerUps = @()
$level.activeColors = @(0,1,2,3)
$level.tileSeed = 359043
$level.spawnPoints = @(foreach ($x in 0..8) { [ordered]@{x=$x;y=10} })
$level.deliveryExits = @()
$level.deliveryRoutes = @()
$level.mossRegrowth.enabled = $false
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.goals = @([ordered]@{family='egg';count=36},[ordered]@{family='violet';count=36})
$level.familiesPresent = @('egg','violet')
$level.introducedFamilies = @()
$level.targetTypeCount = 2
$level.targetTypeLimit = 3
$level.obstaclePlacement = 'Retained full 9x11 opening: four egg rows above four violet rows, three ordinary gem rows below.'
$level.cellOccupancy = 'Full 9x11 board; one egg, violet or gem per cell.'
$level.difficultyIntent = 'Reference-informed geometry; model, device and human difficulty pending.'
$level.lesson = 'Clear the violet bed, then reach the eggs above it.'
$level.validation = 'Candidate only; retained native clear used 16 moves and one owned Book shuffle; exact effect rule is unverified.'
$level.balancePass = [ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; no exact reference rule claim'}
$level.metrics = [ordered]@{activeCells=99;occupiedObstacleCells=72;coveragePercent=72.73;targetTypes=2;damageUnits=72;goalUnits=72}
[IO.File]::WriteAllText($out, ($level | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
