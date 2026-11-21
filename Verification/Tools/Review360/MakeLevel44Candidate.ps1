$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L044.json'
$target = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level44_EggCabinet360.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ($level.globalLevel -ne 44 -or $level.columns -ne 9 -or $level.rows -ne 9) { throw 'Unexpected Level 44 baseline' }
$level.schemaVersion = 5
$level.revision = 'Review360 reference-informed Level 44 egg/cabinet candidate; not active'
$level.name = 'Rainstone Lanterns'
$level.rows = 10
$level.movesProposal = 19
$outside = @{}
foreach ($y in @(8,9)) { foreach ($x in @(0,1)) { $outside["$x,$y"] = $true } }
foreach ($y in @(0,1)) { foreach ($x in @(6,7,8)) { $outside["$x,$y"] = $true } }
$level.activeCells = @(for ($y=0; $y -lt 10; $y++) { for ($x=0; $x -lt 9; $x++) {
    if (-not $outside.ContainsKey("$x,$y")) { [ordered]@{x=$x;y=$y} }
} })
$anchors = @(
    [ordered]@{x=0;y=2}, [ordered]@{x=0;y=4}, [ordered]@{x=0;y=6},
    [ordered]@{x=0;y=0}, [ordered]@{x=2;y=0}, [ordered]@{x=4;y=0}
)
$level.obstacles = @(
    foreach ($anchor in $anchors) { [ordered]@{x=$anchor.x;y=$anchor.y;family='cabinet';hp=5} }
    foreach ($y in 2..9) { foreach ($x in 2..7) { [ordered]@{x=$x;y=$y;family='egg';hp=1;color=-1} } }
)
# Five native winged bodies and a timed TNT were visible in the right-hand lane.
# The local board uses five authored Seekers and one ordinary Bomb. A timed
# event booster is not granted to the player; exact event timing is unverified.
$level.initialPowerUps = @(
    [ordered]@{x=8;y=9;kind=11}, [ordered]@{x=8;y=8;kind=16},
    [ordered]@{x=8;y=5;kind=11}, [ordered]@{x=8;y=4;kind=16},
    [ordered]@{x=8;y=3;kind=21}, [ordered]@{x=8;y=2;kind=11}
)
$level.initialTiles = @(
    [ordered]@{x=8;y=7;color=0}, [ordered]@{x=8;y=6;color=1}
)
$level.activeColors = @(0,1,2,3)
$level.tileSeed = 360044
$level.spawnPoints = @(
    foreach ($x in 0..1) { [ordered]@{x=$x;y=7} }
    foreach ($x in 2..8) { [ordered]@{x=$x;y=9} }
)
$level.deliveryExits = @()
$level.deliveryRoutes = @()
$level.mossRegrowth.enabled = $false
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level | Add-Member -NotePropertyName cabinetHitLimitPerTurn -NotePropertyValue 2 -Force
$level.goals = @([ordered]@{family='egg';count=48},[ordered]@{family='rainlight';count=24})
$level.familiesPresent = @('egg','cabinet')
$level.introducedFamilies = @()
$level.targetTypeCount = 2
$level.targetTypeLimit = 3
$level.obstaclePlacement = '48 eggs in a six-column bank, three cabinets at the left and three along the bottom; eight right-lane cells.'
$level.cellOccupancy = '80 active cells; 48 eggs, six 2x2 cabinets and eight right-lane gems or powers.'
$level.difficultyIntent = 'Reference-informed opening geometry; model, Android and human difficulty pending.'
$level.lesson = 'Open the right lane, clear the eggs and release the lantern bulbs from the cabinets.'
$level.validation = 'Candidate only. The native assisted clear used 22 board debits and a paid +5 Continue; the local 19-move budget and seeker effects require testing.'
$level.balancePass = [ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; no exact reference-rule claim'}
$level.metrics = [ordered]@{activeCells=80;occupiedObstacleCells=72;coveragePercent=90.0;targetTypes=2;damageUnits=78;goalUnits=72}
[IO.File]::WriteAllText($target, ($level | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
