$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L039.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level39_SpiritPillarSoil354.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 39 -or $level.columns -ne 9){throw 'Unexpected Level 39 baseline'}
$level.schemaVersion=5
$level.revision='Review354 reference-informed Level 39 Spirit Box, cased pillar and soil candidate; not active'
$level.rows=10
$level.movesProposal=25
$level.activeCells=@(for($y=0;$y -lt 10;$y++){
    $xs=if($y -eq 6){2..6}elseif($y -eq 7){1..7}else{0..8}
    foreach($x in $xs){[ordered]@{x=$x;y=$y}}
})
# Floor goal 50 of 84 cells: the upper 30 cells and four center cells
# begin cleared, leaving a soil objective under the lower obstacle bank.
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @(
    $level.activeCells | Where-Object { $_.y -ge 6 -or ($_.y -eq 5 -and $_.x -ge 2 -and $_.x -le 5) }
) -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$obstacles=New-Object System.Collections.ArrayList
function AddObstacle([int]$x,[int]$y,[string]$family,[int]$hp,[bool]$horizontal=$false,[bool]$reverse=$false){
    [void]$obstacles.Add([ordered]@{x=$x;y=$y;family=$family;hp=$hp;color=$(if($family -eq 'emerald'){7}else{-1});horizontal=$horizontal;reverse=$reverse})
}
foreach($x in @(0,2,4,6,8)){AddObstacle $x 9 'ghostbox' 1}
foreach($x in 0..8){AddObstacle $x 8 'ghostbox' 1}
foreach($x in 1..7){AddObstacle $x 7 'ghostbox' 1}
foreach($x in 2..6){AddObstacle $x 6 'ghostbox' 1}
foreach($y in @(4,5)){
    AddObstacle 0 $y 'emerald' 4 $true $false
    AddObstacle 8 $y 'emerald' 4 $true $true
    AddObstacle 4 $y 'ghostbox' 1
}
foreach($x in 0..8){AddObstacle $x 0 'emerald' 4}
$level.obstacles=@($obstacles.ToArray())
$level.initialPowerUps=@(foreach($x in @(1,3,5,7)){[ordered]@{x=$x;y=9;kind=21}})
$level.initialTiles=@()
$level.activeColors=@(0,1,2,4)
$level.spawnPoints=@(
    0..8|ForEach-Object{[ordered]@{x=$_;y=9}}
    @(0,1,7,8)|ForEach-Object{[ordered]@{x=$_;y=5}}
)
$level.goals=@([ordered]@{family='emerald';count=13},[ordered]@{family='ghost';count=42},[ordered]@{family='floor';count=50})
$level.familiesPresent=@('emerald','ghostbox')
$level.introducedFamilies=@()
$level.targetTypeCount=3
$level.targetTypeLimit=3
$level.tileSeed=35039
$level.obstaclePlacement='Twenty-eight Spirit Boxes above four horizontal and nine vertical cased pillars; four opening bombs.'
$level.cellOccupancy='All 84 active cells occupied by an obstacle or opening power; four top-row bombs are the first legal actions.'
$level.difficultyIntent='Reference-informed opening. Human difficulty and exact native damage remain unverified.'
$level.validation='Candidate only. Native opening shows 9x10, 84 active cells, 25 moves, 13 pillars, 42 spirits, 50 soil and four TNT. Local Spirit Box and pillar contact rules require Android and balance checks.'
$level.metrics=[ordered]@{activeCells=84;occupiedObstacleCells=80;logicalObstacles=41;coveragePercent=95.2;targetTypes=3;damageUnits=80;goalUnits=105}
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
