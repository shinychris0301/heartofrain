$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L050.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level50_EggSafeFloor366.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 50 -or $level.columns -ne 9 -or $level.rows -ne 9){throw 'Unexpected Level 50 draft'}
$level.schemaVersion=5
$level.revision='Review366 reference-informed Level 50 egg/safe/floor candidate; not active'
$level.name='Chapter One Finale'
$level.rows=11;$level.movesProposal=22
$left=@(3,2,1,0,0,0,0,0,0,0,0)
$right=@(8,8,8,8,8,8,8,7,6,5,4)
$level.activeCells=@(foreach($y in 0..10){foreach($x in $left[$y]..$right[$y]){[ordered]@{x=$x;y=$y}}})
$eggs=@()
$eggs+=@(foreach($y in 0..3){foreach($x in $left[$y]..4){[ordered]@{x=$x;y=$y;family='egg';hp=1}}})
$eggs+=@(foreach($y in 4..6){foreach($x in 0..8){[ordered]@{x=$x;y=$y;family='egg';hp=1}}})
$eggs+=@(foreach($y in 7..10){foreach($x in 3..$right[$y]){[ordered]@{x=$x;y=$y;family='egg';hp=1}}})
if($eggs.Count -ne 55 -or @($level.activeCells).Count -ne 83){throw 'Chapter finale geometry differs'}
$safe=[ordered]@{x=5;y=0;family='safe';hp=10;color=2;safeWidth=4;safeCoinCount=12}
$level.obstacles=@($eggs)+@($safe)
$level.initialPowerUps=@()
$level.initialTiles=@(foreach($y in 7..10){foreach($x in 0..2){[ordered]@{x=$x;y=$y;color=[int](($x+2*$y)%6)}}})
$level.initialTiles | Where-Object {$_.y -eq 10 -and $_.x -in @(0,1,2)} | ForEach-Object {$_.color=if($_.x -eq 1){5}else{2}}
$level.initialTiles | Where-Object {$_.y -eq 9 -and $_.x -eq 1} | ForEach-Object {$_.color=2}
$level.activeColors=@(0,1,2,3,4,5);$level.tileSeed=366050
$level.spawnPoints=@(foreach($x in 0..8){[ordered]@{x=$x;y=if($x -le 4){10}else{14-$x}}})
$level.deliveryExits=@();$level.deliveryRoutes=@();$level.mossRegrowth.enabled=$false
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$covered=@([ordered]@{x=0;y=10},[ordered]@{x=1;y=10},[ordered]@{x=2;y=10},[ordered]@{x=0;y=9})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue $covered -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals=@([ordered]@{family='egg';count=55},[ordered]@{family='coin';count=12},[ordered]@{family='rainlight';count=4},[ordered]@{family='floor';count=79})
$level.familiesPresent=@('egg','safe','cabinet');$level.introducedFamilies=@();$level.targetTypeCount=4;$level.targetTypeLimit=4
$level.obstaclePlacement='55 Rainstone Eggs surround a lower-right four-column Safe, which hides 12 coins and a four-bulb cabinet.'
$level.cellOccupancy='83 active cells in the retained stair-step Chapter finale geometry.'
$level.difficultyIntent='Reference-informed opening only; model, Android and human difficulty pending.'
$level.lesson='Clear the eggs, open the color Safe, collect its coins and bulbs, then spread floor rainlight.'
$level.validation='Candidate only. Retained native opening shows 22 moves, 55 eggs, 12 coins, four bulbs and 79 floor targets; exact native power timing and full route remain unreconciled.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; chapter finale human difficulty unverified'}
$level.metrics=[ordered]@{activeCells=83;occupiedObstacleCells=71;coveragePercent=85.54;targetTypes=4;goalUnits=150}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
