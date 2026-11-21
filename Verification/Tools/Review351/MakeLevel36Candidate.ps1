$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$source=Join-Path $assets 'M47\Data\Levels\C01_L036.json'
$out=Join-Path $assets 'Verification\Candidates\Level36_SpiritCabinetFloor351.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 36 -or $level.columns -ne 9 -or $level.rows -ne 11){throw 'Unexpected Level 36 baseline'}
$level.schemaVersion=5
$level.revision='Review351 reference-informed Level 36 spirit, cabinet and spreading floor candidate; not active'
$level.columns=9;$level.rows=11;$level.movesProposal=30
$level.obstaclePlacement='Ten two-by-two cabinets on left/right banks and nineteen Spirit Boxes in a central stem.'
$level.cellOccupancy='One gem, power or obstacle per cell except four initially covered and empty floor cells.'
$outside=@{}
foreach($topRow in @(0,1)){foreach($x in @(7,8)){$outside["$x,$(10-$topRow)"]=$true}}
foreach($topRow in @(9,10)){foreach($x in @(0,1,5,6,7,8)){$outside["$x,$(10-$topRow)"]=$true}}
$level.activeCells=@(for($y=0;$y -lt 11;$y++){for($x=0;$x -lt 9;$x++){
    if(-not $outside.ContainsKey("$x,$y")){[ordered]@{x=$x;y=$y}}
}})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @(5..8|ForEach-Object{[ordered]@{x=$_;y=2}}) -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$cabinetAnchors=@(
    [ordered]@{x=0;y=4},[ordered]@{x=2;y=4},[ordered]@{x=0;y=2},[ordered]@{x=2;y=2},
    [ordered]@{x=5;y=7},[ordered]@{x=7;y=7},[ordered]@{x=5;y=5},[ordered]@{x=7;y=5},
    [ordered]@{x=5;y=3},[ordered]@{x=7;y=3}
)
$obstacles=New-Object System.Collections.ArrayList
$occupied=@{}
foreach($anchor in $cabinetAnchors){
    [void]$obstacles.Add([ordered]@{x=$anchor.x;y=$anchor.y;family='cabinet';hp=5})
    foreach($dy in @(0,1)){foreach($dx in @(0,1)){$occupied["$($anchor.x+$dx),$($anchor.y+$dy)"]=$true}}
}
foreach($topRow in @(0,1)){foreach($x in @(4,5,6)){
    $y=10-$topRow;[void]$obstacles.Add([ordered]@{x=$x;y=$y;family='ghostbox';hp=1});$occupied["$x,$y"]=$true
}}
foreach($topRow in 2..8){$y=10-$topRow;[void]$obstacles.Add([ordered]@{x=4;y=$y;family='ghostbox';hp=1});$occupied["4,$y"]=$true}
foreach($topRow in @(9,10)){foreach($x in @(2,3,4)){
    $y=10-$topRow;[void]$obstacles.Add([ordered]@{x=$x;y=$y;family='ghostbox';hp=1});$occupied["$x,$y"]=$true
}}
$level.obstacles=@($obstacles.ToArray())
$level.goals=@([ordered]@{family='ghost';count=24},[ordered]@{family='rainlight';count=40},[ordered]@{family='floor';count=79})
$level.initialPowerUps=@(
    [ordered]@{x=3;y=10;kind=21},[ordered]@{x=1;y=9;kind=21},
    [ordered]@{x=1;y=6;kind=21},[ordered]@{x=2;y=6;kind=21},[ordered]@{x=3;y=6;kind=21}
)
foreach($p in $level.initialPowerUps){$occupied["$($p.x),$($p.y)"]=$true}
$floorEmpty=@{};foreach($c in $level.coveredFloorCells){$floorEmpty["$($c.x),$($c.y)"]=$true}
# Four colors and staggered diagonals avoid an opening free match while
# keeping the small left-hand starting pocket playable.
$colors=@(0,1,2,4)
$level.initialTiles=@(foreach($cell in $level.activeCells){
    $x=$cell.x;$y=$cell.y;if($occupied.ContainsKey("$x,$y")-or $floorEmpty.ContainsKey("$x,$y")){continue}
    [ordered]@{x=$x;y=$y;color=$colors[(($x*3+$y*5+[int][Math]::Floor($x/2))%4)]}
})
$level.activeColors=$colors
$level.spawnPoints=@(
    0..6|ForEach-Object{[ordered]@{x=$_;y=10}}
    7..8|ForEach-Object{[ordered]@{x=$_;y=8}}
)
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName cabinetHitLimitPerTurn -NotePropertyValue 2 -Force
$level|Add-Member -NotePropertyName ghostReleaseLimitPerTurn -NotePropertyValue 0 -Force
$level.familiesPresent=@('ghostbox','cabinet')
$level.introducedFamilies=@()
$level.targetTypeCount=3
$level.tileSeed=35036
$level.validation='Candidate only. Native opening: 83 active cells, 30 moves, 24 Ghosts, 40 Bulbs, 79 uncovered Syrup and five visible Bombs. This uses original local art and modeled permanent floor spreading; exact native physics and balance are unverified.'
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
