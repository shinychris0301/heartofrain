$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L038.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level38_CrateCabinetFloor353.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 38 -or $level.columns -ne 9 -or $level.rows -ne 11){throw 'Unexpected Level 38 baseline'}
$level.schemaVersion=5
$level.revision='Review353 reference-informed Level 38 crate, cabinet and spreading floor candidate; not active'
$level.movesProposal=27
$level.activeCells=@(for($y=0;$y -lt 11;$y++){for($x=0;$x -lt 9;$x++){[ordered]@{x=$x;y=$y}}})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @(
    [ordered]@{x=0;y=0},[ordered]@{x=1;y=0},[ordered]@{x=0;y=1},[ordered]@{x=1;y=1}
) -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$obstacles=New-Object System.Collections.ArrayList
$occupied=@{}
function AddObstacle([int]$x,[int]$y,[string]$family,[int]$hp){
    [void]$obstacles.Add([ordered]@{x=$x;y=$y;family=$family;hp=$hp});
    if($family -eq 'cabinet'){foreach($dy in @(0,1)){foreach($dx in @(0,1)){$occupied["$($x+$dx),$($y+$dy)"]=$true}}}
    else{$occupied["$x,$y"]=$true}
}
foreach($y in @(6,7)){foreach($x in 0..7){AddObstacle $x $y 'crate' 1}}
foreach($y in 0..5){foreach($x in @(6,7)){AddObstacle $x $y 'crate' 1}}
foreach($y in @(2,3)){foreach($x in 0..3){AddObstacle $x $y 'crate' 2}}
foreach($y in @(0,1)){foreach($x in @(2,3)){AddObstacle $x $y 'crate' 2}}
foreach($x in @(0,2,4)){AddObstacle $x 4 'cabinet' 5}
AddObstacle 4 2 'cabinet' 5
AddObstacle 4 0 'cabinet' 5
$level.obstacles=@($obstacles.ToArray())
$level.initialPowerUps=@(
    [ordered]@{x=2;y=10;kind=21},[ordered]@{x=3;y=10;kind=21},
    [ordered]@{x=2;y=9;kind=21},[ordered]@{x=6;y=9;kind=21},[ordered]@{x=0;y=8;kind=21}
)
foreach($p in $level.initialPowerUps){$occupied["$($p.x),$($p.y)"]=$true}
$empty=@{};foreach($cell in $level.coveredFloorCells){$empty["$($cell.x),$($cell.y)"]=$true}
$colors=@(0,1,2,4)
$level.initialTiles=@(foreach($cell in $level.activeCells){
    $x=$cell.x;$y=$cell.y
    if($occupied.ContainsKey("$x,$y")-or $empty.ContainsKey("$x,$y")){continue}
    [ordered]@{x=$x;y=$y;color=$colors[(($x*3+$y*5+[int][Math]::Floor($x/2))%4)]}
})
$level.activeColors=$colors
$level.spawnPoints=@(0..8|ForEach-Object{[ordered]@{x=$_;y=10}})
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.goals=@([ordered]@{family='crate';count=40},[ordered]@{family='rainlight';count=20},[ordered]@{family='floor';count=95})
$level.familiesPresent=@('crate','cabinet')
$level.introducedFamilies=@()
$level.targetTypeCount=3
$level.targetTypeLimit=3
$level.tileSeed=35038
$level.obstaclePlacement='Forty crates on the upper shelf and lower flanks; five two-by-two cabinets in a staggered lower bank.'
$level.cellOccupancy='One tile, power or obstacle per active cell except four initially covered and empty lower-left floor cells.'
$level.difficultyIntent='Native 8x11 reference widened to the approved nine columns; exact native damage and human difficulty remain unverified.'
$level.validation='Candidate only. Native opening: 8x11, 27 moves, 40 crates, 20 bulbs, 84 uncovered Syrup and five winged bombs. This approved 9x11 adaptation retains the obstacle counts and four covered cells; floor target becomes 95.'
$level.metrics=[ordered]@{activeCells=99;occupiedObstacleCells=60;logicalObstacles=45;coveragePercent=60.6;targetTypes=3;damageUnits=77;goalUnits=155}
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
