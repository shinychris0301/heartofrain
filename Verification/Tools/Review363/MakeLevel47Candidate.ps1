$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L047.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level47_CrateSpiritFloor363.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 47 -or $level.columns -ne 9 -or $level.rows -ne 9){throw 'Unexpected Level 47 draft'}
$level.schemaVersion=5
$level.revision='Review363 reference-informed Level 47 crate/spirit/floor candidate; not active'
$level.name='Lantern Passage'
$level.rows=11
$level.movesProposal=20
$level.activeCells=@(foreach($y in 0..10){foreach($x in 0..8){if($x -ne 4 -or $y -le 4){[ordered]@{x=$x;y=$y}}}})
$obstacles=@(foreach($y in 0..7){foreach($x in 0..3){[ordered]@{x=$x;y=$y;family='crate';hp=2}}})
$obstacles+=@(foreach($y in 0..10){foreach($x in 5..8){[ordered]@{x=$x;y=$y;family='ghostbox';hp=1}}})
$level.obstacles=$obstacles
$level.initialPowerUps=@(
    [ordered]@{x=0;y=10;kind=11},[ordered]@{x=3;y=10;kind=16},
    [ordered]@{x=0;y=9;kind=11},[ordered]@{x=3;y=9;kind=16},
    [ordered]@{x=2;y=8;kind=11}
)
$occupied=@{};foreach($o in $obstacles){$occupied["$($o.x),$($o.y)"]=$true};foreach($p in $level.initialPowerUps){$occupied["$($p.x),$($p.y)"]=$true}
$level.initialTiles=@(foreach($c in $level.activeCells){if(-not $occupied.ContainsKey("$($c.x),$($c.y)")){[ordered]@{x=$c.x;y=$c.y;color=[int](($c.x+2*$c.y)%4)}}})
$level.activeColors=@(0,1,2,3)
$level.tileSeed=363047
$level.spawnPoints=@(foreach($x in @(0,1,2,3,5,6,7,8)){[ordered]@{x=$x;y=10}};[ordered]@{x=4;y=4})
$level.deliveryExits=@();$level.deliveryRoutes=@();$level.mossRegrowth.enabled=$false
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName anchoredCrates -NotePropertyValue $true -Force
$covered=@(foreach($y in 0..10){foreach($x in 5..8){[ordered]@{x=$x;y=$y}}};foreach($y in 0..4){[ordered]@{x=4;y=$y}};foreach($x in 0..3){[ordered]@{x=$x;y=0}})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue $covered -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals=@([ordered]@{family='crate';count=32},[ordered]@{family='ghost';count=30},[ordered]@{family='floor';count=40})
$level.familiesPresent=@('crate','ghostbox')
$level.introducedFamilies=@()
$level.targetTypeCount=3;$level.targetTypeLimit=3
$level.obstaclePlacement='32 two-hit crates in the left bank; 44 Spirit Boxes in the right bank; five opening Seekers.'
$level.cellOccupancy='93 active cells with a six-cell center passage cutout; native screenshot geometry adapted to nine columns.'
$level.difficultyIntent='Reference-informed opening only; model, Android and human difficulty pending.'
$level.lesson='Open the crate bank, release spirits from the boxes and spread rainlight floor across the center passage.'
$level.validation='Candidate only. Retained opening shows 20 moves, 32 crates, 30 spirits and 40 floor targets; full native route remains unreconciled.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; native effect parity and human difficulty need review'}
$level.metrics=[ordered]@{activeCells=93;occupiedObstacleCells=76;coveragePercent=81.72;targetTypes=3;goalUnits=102}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
