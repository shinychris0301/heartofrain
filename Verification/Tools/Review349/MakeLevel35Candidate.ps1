$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$prior=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L035.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level35_VioletLaser349.json'
$level=Get-Content -LiteralPath $prior -Raw|ConvertFrom-Json
if($level.globalLevel -ne 35 -or $level.columns -ne 9 -or $level.rows -ne 11){throw 'Unexpected Level 35 baseline'}
$level.schemaVersion=5
$level.revision='Review349 reference-informed Level 35 violet field and laser candidate; not active'
$level.columns=9
$level.rows=10
$level.movesProposal=18
$level.targetTypeCount=2
$level.difficultyIntent='Reference-informed violet field and two laser locks; human difficulty unverified.'
$level.obstaclePlacement='Violet field in columns 0-4; two vertical two-cell laser locks in column 8.'
$level.cellOccupancy='One tile or one violet/laser body per active cell; no overlaps.'
$level.activeCells=@(for($y=9;$y -ge 0;$y--){for($x=0;$x -lt 9;$x++){if($x -lt 8 -or $y -in @(2,3,6,7)){[ordered]@{x=$x;y=$y}}}})
$level.obstacles=@(
    for($y=0;$y -lt 10;$y++){for($x=0;$x -lt 5;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=2}}}
    [ordered]@{x=8;y=2;family='laser';hp=3;footprint=[ordered]@{width=1;height=2}}
    [ordered]@{x=8;y=6;family='laser';hp=3;footprint=[ordered]@{width=1;height=2}}
)
$level.goals=@([ordered]@{family='violet';count=50},[ordered]@{family='laser';count=2})
$level.initialPowerUps=@(
    [ordered]@{x=6;y=3;kind=21},[ordered]@{x=7;y=3;kind=21},
    [ordered]@{x=7;y=2;kind=21},[ordered]@{x=6;y=0;kind=21},[ordered]@{x=7;y=0;kind=21}
)
$powerKeys=@{};foreach($p in $level.initialPowerUps){$powerKeys["$($p.x),$($p.y)"]=$true}
$colors=@(0,1,2,4)
$level.initialTiles=@(for($y=0;$y -lt 10;$y++){for($x=5;$x -lt 8;$x++){
    if(-not $powerKeys.ContainsKey("$x,$y")){[ordered]@{x=$x;y=$y;color=$colors[($x+2*$y)%4]}}
}})
$level.activeColors=$colors
$level.spawnPoints=@(0..7|ForEach-Object{[ordered]@{x=$_;y=9}})
$level.deliveryExits=@()
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.familiesPresent=@('violet','laser')
$level.introducedFamilies=@()
$level.tileSeed=35035
$level.validation='Candidate only. Native Level 35 opening has 18 moves, 50 violet cells, two laser locks and five visible bombs; native assisted clear used 15 moves. This 9-column layout retains the observed footprint, but exact move outcomes are not asserted.'
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 40)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
