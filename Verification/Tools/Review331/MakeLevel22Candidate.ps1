$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L022.json'
$destination=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level22_CrateCabinets331.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
$rows=@(
    'GGYG#RYYR',
    'RGR###RYR',
    'GR#####RY',
    'Y#######G'
)
$colors=@{R=2;G=1;Y=4;B=5}
$active=@(foreach($y in 0..10){foreach($x in 0..8){
    if($y -lt 2 -and $x -in @(0,1,4,7,8)){continue}
    @{x=$x;y=$y}
}})
$tiles=@()
for($row=0;$row -lt 4;$row++){
    if($rows[$row].Length -ne 9){throw "Bad top row $row"}
    for($x=0;$x -lt 9;$x++){
        $symbol=[string]$rows[$row][$x]
        if($symbol -eq '#'){continue}
        $tiles+=@{x=$x;y=10-$row;color=$colors[$symbol]}
    }
}
$cabinets=@(
    @{x=0;y=2;family='cabinet';hp=5},@{x=7;y=2;family='cabinet';hp=5},
    @{x=2;y=0;family='cabinet';hp=5},@{x=5;y=0;family='cabinet';hp=5}
)
$reserved=@{}
foreach($cabinet in $cabinets){foreach($dy in 0..1){foreach($dx in 0..1){
    $reserved["$($cabinet.x+$dx),$($cabinet.y+$dy)"]=$true
}}}
foreach($tile in $tiles){$reserved["$($tile.x),$($tile.y)"]=$true}
$crates=@(foreach($cell in $active){
    if(-not $reserved.ContainsKey("$($cell.x),$($cell.y)")){
        @{x=$cell.x;y=$cell.y;family='crate';hp=1}
    }
})
if($active.Count -ne 89 -or $tiles.Count -ne 20 -or $crates.Count -ne 53){
    throw "Opening count differs: active=$($active.Count) tiles=$($tiles.Count) crates=$($crates.Count)"
}
$level.revision='Review331 isolated Level 22 crate and lantern-cabinet candidate'
$level.columns=9;$level.rows=11;$level.movesProposal=27;$level.tileSeed=58222
$level.activeCells=$active;$level.initialTiles=$tiles
$level.obstacles=@($cabinets)+@($crates)
$level.activeColors=@(1,2,4,5)
$level.spawnPoints=@(foreach($x in 0..8){@{x=$x;y=10}})
$level.goals=@(@{family='crate';count=53},@{family='rainlight';count=16})
$level.mossRegrowth=$null
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName cabinetHitLimitPerTurn -NotePropertyValue 2 -Force
$level|Add-Member -NotePropertyName anchoredCrates -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName freeOpeningAxe -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName freeOpeningAxeColumn -NotePropertyValue 4 -Force
$level.introduces='freeOpeningAxe';$level.introducedFamilies=@();$level.familiesPresent=@('crate','cabinet')
$level.introductionTitle='Free Axe'
$level.introductionInstruction='The opening Axe clears the center column for free. Then open cabinets and collect all lantern lights.'
$level.lesson=$level.introductionInstruction
$level.difficultyIntent='Dense obstacle field with a free opening column clear'
$level.metrics.status='REVIEW331_MODEL_CHECK_PENDING';$level.metrics.activeCells=89;$level.metrics.occupiedObstacleCells=69;$level.metrics.coveragePercent=77.53
$level.validation.status='REVIEW331_NOT_VALIDATED'
$level.balancePass.status='REVIEW331_NOT_VALIDATED'
$level.balancePass.scope='Observed 9x11/27/53 crates/16 bulbs/4 shutters; local Axe substitutes reference Cannon. No human balance claim.'
[IO.File]::WriteAllText($destination,($level|ConvertTo-Json -Depth 16)+"`n",[Text.UTF8Encoding]::new($false))
if(-not (Test-Path -LiteralPath ($destination+'.meta'))){
    [IO.File]::WriteAllText($destination+'.meta',"fileFormatVersion: 2`nguid: 9754a6ee1b8d4165b9cce1f22e331022`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n",[Text.UTF8Encoding]::new($false))
}
Write-Output "Level 22 review-only candidate: $destination"
