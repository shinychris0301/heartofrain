$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L032.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level32_SoilBars344.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@();$cleared=@();$tiles=@();$powers=@()
$powerAt=@{'0,2'=11;'1,5'=16;'2,0'=11;'2,3'=11;'2,5'=16}
$colors=@(1,2,4,5)
for($r=0;$r -lt 9;$r++){
    for($x=0;$x -lt 9;$x++){
        $y=8-$r;$active+=@([ordered]@{x=$x;y=$y})
        if($r -lt 5){$cleared+=@([ordered]@{x=$x;y=$y})}
        if($r -ge 3){continue}
        $key="$r,$x";if($powerAt.ContainsKey($key)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powerAt[$key]})}
        else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
    }
}
if($active.Count -ne 81 -or $cleared.Count -ne 45 -or $powers.Count -ne 5 -or $tiles.Count -ne 22){throw 'Level 32 candidate inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review344 reference-informed Level 32 bare Soil and twin bar candidate; not active'
SetField 'columns' 9
SetField 'rows' 9
SetField 'cellOccupancy' 'Upper three rows have one tile or power per cell; two fixed bars occupy the next rows; lower four Soil rows start bare.'
SetField 'soilMode' $true
SetField 'soilStartsBare' $true
SetField 'activeCells' $active
SetField 'coveredFloorCells' $cleared
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' @(
    [ordered]@{x=0;y=5;family='emerald';hp=9;color=3;horizontal=$true;reverse=$false},
    [ordered]@{x=8;y=4;family='emerald';hp=9;color=3;horizontal=$true;reverse=$true}
)
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58332
SetField 'spawnPoints' @(0..8|ForEach-Object{[ordered]@{x=$_;y=8}})
SetField 'deliveryExits' @()
SetField 'movesProposal' 18
SetField 'goals' @([ordered]@{family='emerald';count=2},[ordered]@{family='floor';count=36})
SetField 'familiesPresent' @('emerald','soil')
SetField 'introducedFamilies' @()
SetField 'introduces' ''
SetField 'introducesVariant' 'bare_soil_below_horizontal_bars'
SetField 'targetTypeCount' 2
SetField 'difficultyIntent' 'Break both horizontal barriers to let tiles enter the bare Soil zone; then clear Soil by matches or power contacts.'
SetField 'lesson' 'Open the two bars, then match on the soil.'
SetField 'introductionTitle' 'Open the soil garden'
SetField 'introductionInstruction' 'Break the bars and match on soil cells to clear them.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=81;soilCells=36;bareCells=36;coveragePercent=44.44})
SetField 'integrationNotes' @(
    'Native Level 32 is 8x9/72 cells with 18 moves, two horizontal bars, 32 initially bare Soil cells, and five Sky Drop power bodies.',
    'The app requires nine columns: this candidate extends the full board to 9x9 and bottom Soil to 36 cells. Two nine-section amethyst Emerald bars preserve the blocking structure.',
    'Five opening Seekers are a no-inventory adaptation; exact native event timing and human difficulty remain unverified.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW344_NOT_HUMAN_VALIDATED';scope='Native 17-action assisted clear; local model and device testing required.'})
SetField 'validation' ([ordered]@{status='REVIEW344_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $false
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
$metaTemplate=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level31_Soil343.json.meta'))
[IO.File]::WriteAllText($target+'.meta',$metaTemplate.Replace('a14d7dff3d64404f8a80f73ec7430331','a14d7dff3d64404f8a80f73ec7440344'),[Text.UTF8Encoding]::new($false))
Write-Output $target
