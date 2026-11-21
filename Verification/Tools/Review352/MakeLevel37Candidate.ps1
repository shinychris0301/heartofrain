$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L037.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level37_VioletEmeraldCrate352.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 37 -or $level.columns -ne 9 -or $level.rows -ne 11){throw 'Unexpected Level 37 baseline'}
$level.schemaVersion=5
$level.revision='Review352 reference-informed Level 37 violet, emerald and crate candidate; not active'
$level.movesProposal=17
$level.activeCells=@(for($y=0;$y -lt 11;$y++){for($x=0;$x -lt 9;$x++){[ordered]@{x=$x;y=$y}}})
$level.obstacles=@(
    for($y=8;$y -le 10;$y++){for($x=1;$x -le 8;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=1}}}
    for($y=0;$y -le 7;$y++){for($x=1;$x -le 3;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=1}}}
    for($x=4;$x -le 8;$x++){[ordered]@{x=$x;y=3;family='emerald';hp=5}}
    for($y=0;$y -le 2;$y++){for($x=4;$x -le 8;$x++){[ordered]@{x=$x;y=$y;family='crate';hp=2}}}
)
$level.initialPowerUps=@(
    [ordered]@{x=0;y=8;kind=21},[ordered]@{x=0;y=5;kind=21},
    [ordered]@{x=0;y=4;kind=21},[ordered]@{x=0;y=2;kind=21},[ordered]@{x=0;y=0;kind=21}
)
$level.initialTiles=@(
    [ordered]@{x=0;y=10;color=2},[ordered]@{x=0;y=9;color=2},
    [ordered]@{x=0;y=7;color=2},[ordered]@{x=0;y=6;color=1},
    [ordered]@{x=0;y=3;color=1},[ordered]@{x=0;y=1;color=2}
)
$level.activeColors=@(0,1,2,4)
$level.spawnPoints=@(0..8|ForEach-Object{[ordered]@{x=$_;y=10}})
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.goals=@([ordered]@{family='crate';count=15},[ordered]@{family='emerald';count=5},[ordered]@{family='violet';count=48})
$level.familiesPresent=@('crate','emerald','violet')
$level.introducedFamilies=@()
$level.targetTypeCount=3
$level.targetTypeLimit=3
$level.tileSeed=35037
$level.obstaclePlacement='Forty-eight violet cells above and left of five five-section emerald pillars; fifteen two-hit crates under the pillars.'
$level.cellOccupancy='Each of 99 active cells begins with one obstacle, gem or opening bomb; emerald bodies occupy five cells each.'
$level.difficultyIntent='Reference-informed opening and 17-move budget; exact native damage and human difficulty remain unverified.'
$level.validation='Candidate only. Retained native opening shows 17 moves, 15 crates, five emeralds, 48 violet cells and five winged bombs. The local two-hit crate and one-hit violet choices require device and playability checks.'
$level.metrics=[ordered]@{activeCells=99;occupiedObstacleCells=88;logicalObstacles=68;coveragePercent=88.9;targetTypes=3;damageUnits=103;goalUnits=68}
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
