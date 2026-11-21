$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L020.json'
$destination=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level20_ThreePhaseSafe329.json'
$level=Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
$ghosts=@()
foreach($y in 0..2){foreach($x in 0,2,4,6,8){$ghosts+=@{x=$x;y=$y}}}
foreach($x in 2,4,6){$ghosts+=@{x=$x;y=3}}
$ghosts+=@{x=4;y=4}
if($ghosts.Count -ne 19){throw 'Deferred Spirit Box count differs'}
$violets=@()
foreach($y in 9,10){foreach($x in 0..8){$violets+=@{x=$x;y=$y;family='violet';hp=1}}}
foreach($x in 0,1,2,6,7,8){$violets+=@{x=$x;y=8;family='violet';hp=1}}
foreach($x in 0,1,7,8){$violets+=@{x=$x;y=7;family='violet';hp=1}}
foreach($x in 0,8){$violets+=@{x=$x;y=6;family='violet';hp=1}}
if($violets.Count -ne 30){throw 'Opening violet count differs'}
$tiles=@()
foreach($spec in @(
    @{y=8;first=3;last=5},@{y=7;first=2;last=6},@{y=6;first=1;last=7}
)){
    for($x=$spec.first;$x -le $spec.last;$x++){$tiles+=@{x=$x;y=$spec.y;color=if(($x-$spec.first)%2 -eq 0){2}else{5}}}
}
# Each visible row begins red and alternates red/blue.
$level.revision='Review329 isolated Level 20 three-phase Safe candidate'
$level.columns=9;$level.rows=11;$level.movesProposal=31;$level.tileSeed=36020
$level.activeCells=@(foreach($y in 0..10){foreach($x in 0..8){@{x=$x;y=$y}}})
$level.spawnPoints=@(foreach($x in 0..8){@{x=$x;y=10}})
$level.initialTiles=$tiles
$level.obstacles=@($violets)+@(@{x=0;y=0;family='safe';hp=10;color=2;safeWidth=9;safeCoinCount=35})
$level | Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue $ghosts -Force
$level | Add-Member -NotePropertyName safeRevealGhostCells -NotePropertyValue $ghosts -Force
$level.activeColors=@(1,2,4,5)
$level.goals=@(@{family='ghost';count=32},@{family='coin';count=35},@{family='violet';count=30},@{family='floor';count=80})
$level.mossRegrowth=$null
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$json=$level|ConvertTo-Json -Depth 15
[System.IO.File]::WriteAllText($destination,$json+"`n",[System.Text.UTF8Encoding]::new($false))
if(-not (Test-Path -LiteralPath ($destination+'.meta'))){
    $meta="fileFormatVersion: 2`nguid: 4bce266b81db447aa34b3290fa1e3290`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    [System.IO.File]::WriteAllText($destination+'.meta',$meta,[System.Text.UTF8Encoding]::new($false))
}
Write-Output "Level 20 review-only candidate: $destination"
