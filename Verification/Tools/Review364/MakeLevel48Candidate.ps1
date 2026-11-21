$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L048.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level48_VioletEmeraldFloor364.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 48 -or $level.columns -ne 9 -or $level.rows -ne 9){throw 'Unexpected Level 48 draft'}
$level.schemaVersion=5
$level.revision='Review364 reference-informed Level 48 violet/emerald/floor candidate; not active'
$level.name='Violet Lantern Court'
$level.rows=11;$level.movesProposal=22
$level.activeCells=@(foreach($y in 0..10){foreach($x in 0..8){[ordered]@{x=$x;y=$y}}})
$obstacles=@([ordered]@{x=4;y=0;family='emerald';hp=11})
foreach($y in 4..10){foreach($x in @(0,1,2,3,5,6,7,8)){$obstacles+=[ordered]@{x=$x;y=$y;family='violet';hp=1}}}
$level.obstacles=$obstacles
$level.initialPowerUps=@()
$level.initialTiles=@(foreach($y in 0..3){foreach($x in @(0,1,2,3,5,6,7,8)){[ordered]@{x=$x;y=$y;color=[int](($x+3*$y)%4)}}})
$level.initialTiles | Where-Object { $_.y -eq 0 -and $_.x -in @(0,1,2) } | ForEach-Object {
    $_.color = if ($_.x -eq 1) { 1 } else { 0 }
}
$level.initialTiles | Where-Object { $_.y -eq 1 -and $_.x -eq 1 } | ForEach-Object { $_.color = 0 }
$level.activeColors=@(0,1,2,3);$level.tileSeed=364048
$level.spawnPoints=@(foreach($x in 0..8){[ordered]@{x=$x;y=10}})
$level.deliveryExits=@();$level.deliveryRoutes=@();$level.mossRegrowth.enabled=$false
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$covered=@(foreach($x in 0..8){[ordered]@{x=$x;y=0}};[ordered]@{x=4;y=1})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue $covered -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals=@([ordered]@{family='emerald';count=1},[ordered]@{family='violet';count=56},[ordered]@{family='floor';count=89})
$level.familiesPresent=@('emerald','violet');$level.introducedFamilies=@();$level.targetTypeCount=3;$level.targetTypeLimit=3
$level.obstaclePlacement='Two 28-cell Violet banks flank one eleven-section Emerald bar; bottom four rows remain playable.'
$level.cellOccupancy='99 active cells; retained full nine-column native geometry.'
$level.difficultyIntent='Reference-informed opening only; model, Android and human difficulty pending.'
$level.lesson='Open the Violet banks, remove the center bar and spread rainlight floor.'
$level.validation='Candidate only. Retained opening shows 22 moves, one Emerald, 56 Violets and 89 floor targets; native full route remains unreconciled.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; native effects and human difficulty need review'}
$level.metrics=[ordered]@{activeCells=99;occupiedObstacleCells=67;coveragePercent=67.68;targetTypes=3;goalUnits=146}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
