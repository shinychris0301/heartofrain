$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L049.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level49_CrateEggFloor365.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 49 -or $level.columns -ne 9 -or $level.rows -ne 9){throw 'Unexpected Level 49 draft'}
$level.schemaVersion=5
$level.revision='Review365 reference-informed Level 49 after-tutorial candidate; not active'
$level.name='Wellhead Chambers'
$level.rows=11;$level.movesProposal=31
$level.activeCells=@(foreach($y in 0..10){foreach($x in 0..8){if($y -ne 0 -or $x -notin @(0,4,8)){[ordered]@{x=$x;y=$y}}}})
$crates=@()
$crates+=@(foreach($x in @(1,2,3,5,6,7)){[ordered]@{x=$x;y=0;family='crate';hp=2}})
foreach($y in 1..2){$crates+=@(foreach($x in @(0,1,2,3,5,6,7,8)){[ordered]@{x=$x;y=$y;family='crate';hp=2}})}
foreach($y in 3..4){$crates+=@(foreach($x in @(0,1,7,8)){[ordered]@{x=$x;y=$y;family='crate';hp=2}})}
foreach($y in 5..6){$crates+=@(foreach($x in @(0,8)){[ordered]@{x=$x;y=$y;family='crate';hp=2}})}
$eggs=@()
foreach($y in 3..4){$eggs+=@(foreach($x in 2..6){[ordered]@{x=$x;y=$y;family='egg';hp=1}})}
foreach($y in 5..6){$eggs+=@(foreach($x in 1..7){[ordered]@{x=$x;y=$y;family='egg';hp=1}})}
$eggs+=@(foreach($x in 0..8){[ordered]@{x=$x;y=7;family='egg';hp=1}})
$eggs+=@(foreach($x in 3..6){[ordered]@{x=$x;y=8;family='egg';hp=1}})
if($crates.Count -ne 34 -or $eggs.Count -ne 37){throw 'Obstacle count differs from retained post-tutorial frame'}
$level.obstacles=@($crates+$eggs)
$level.initialPowerUps=@()
$occupied=@{};foreach($o in $level.obstacles){$key="$($o.x),$($o.y)";if($occupied.ContainsKey($key)){throw "Obstacle overlap $key"};$occupied[$key]=$true}
$level.initialTiles=@(foreach($c in $level.activeCells){if(-not $occupied.ContainsKey("$($c.x),$($c.y)")){[ordered]@{x=$c.x;y=$c.y;color=[int](($c.x+2*$c.y)%4)}}})
$level.initialTiles | Where-Object {$_.y -eq 10 -and $_.x -in @(0,1,2)} | ForEach-Object {$_.color=if($_.x -eq 1){1}else{0}}
$level.initialTiles | Where-Object {$_.y -eq 9 -and $_.x -eq 1} | ForEach-Object {$_.color=0}
$level.activeColors=@(0,1,2,3);$level.tileSeed=365049
$level.spawnPoints=@(foreach($x in 0..8){[ordered]@{x=$x;y=10}})
$level.deliveryExits=@();$level.deliveryRoutes=@();$level.mossRegrowth.enabled=$false
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName anchoredCrates -NotePropertyValue $true -Force
$covered=@(foreach($x in @(1,2,3,5,6,7)){[ordered]@{x=$x;y=0}};foreach($x in @(2,3,5)){[ordered]@{x=$x;y=1}})
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue $covered -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level.goals=@([ordered]@{family='crate';count=34},[ordered]@{family='egg';count=37},[ordered]@{family='floor';count=87})
$level.familiesPresent=@('crate','egg');$level.introducedFamilies=@();$level.targetTypeCount=3;$level.targetTypeLimit=3
$level.obstaclePlacement='34 two-stage crates below and beside 37 eggs, retaining the dense post-tutorial frame.'
$level.cellOccupancy='96 active cells; three cutouts along the bottom border.'
$level.difficultyIntent='Reference-informed post-tutorial frame only; model, Android and human difficulty pending.'
$level.lesson='Break the crate bank, clear the eggs, and spread floor rainlight.'
$level.validation='Candidate only. Retained reference shows 32 moves and 85 crates before a guided orb combination, then 31 moves, 34 crates, 37 eggs and 87 floor targets. The guided combo and overlapping hidden eggs are not represented by this board.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; guided native combo and human difficulty unverified'}
$level.metrics=[ordered]@{activeCells=96;occupiedObstacleCells=71;coveragePercent=73.96;targetTypes=3;goalUnits=158}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
