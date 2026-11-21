$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L041.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level41_Egg356.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 41 -or $level.columns -ne 9 -or $level.rows -ne 9){throw 'Unexpected Level 41 baseline'}
$level.schemaVersion=5
$level.revision='Review356 reference-informed Level 41 egg candidate; not active'
$level.name='Rainstone Nest'
$level.movesProposal=18
$level.activeCells=@(foreach($y in 0..8){foreach($x in 0..8){[ordered]@{x=$x;y=$y}}})
$level.obstacles=@(foreach($y in 0..8){foreach($x in 0..6){[ordered]@{x=$x;y=$y;family='egg';hp=1;color=-1}}})
# The retained native opening has seven egg columns and two gem columns.
# Its right blue swipe is legal without placing a starting match on the board.
$right=@(
    @(0,3), @(1,2), @(3,0), @(3,1), @(1,1),
    @(1,0), @(0,3), @(3,1), @(3,2)
)
$level.initialTiles=@(foreach($row in 0..8){foreach($offset in 0..1){
    [ordered]@{x=7+$offset;y=8-$row;color=$right[$row][$offset]}
}})
$level.initialPowerUps=@()
$level.activeColors=@(0,1,2,3)
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.spawnPoints=@(foreach($x in 0..8){[ordered]@{x=$x;y=8}})
$level.deliveryExits=@()
$level.deliveryRoutes=@()
$level.mossRegrowth.enabled=$false
$level.goals=@([ordered]@{family='egg';count=63})
$level.familiesPresent=@('egg')
$level.introducedFamilies=@('egg')
$level.targetTypeCount=1
$level.targetTypeLimit=3
$level.tileSeed=356041
$level.obstaclePlacement='Seven full egg columns; two opening gem columns at right, copied from the retained Level 41 geometry.'
$level.cellOccupancy='Full 9x9 board; one egg or gem per active cell.'
$level.difficultyIntent='Reference-informed opening, pending model and device validation.'
$level.validation='Candidate only; native first action clears 20 eggs, but the exact egg rule is not established.'
$level.metrics=[ordered]@{activeCells=81;occupiedObstacleCells=63;coveragePercent=77.78;targetTypes=1;damageUnits=63;goalUnits=63}
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
