$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L033.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level33_SpiritSoil345.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@();$cleared=@();$tiles=@();$powers=@();$boxes=@()
$powerAt=@{'0,0'=11;'0,1'=16;'0,3'=11;'3,4'=7;'3,6'=16;'5,8'=11}
$colors=@(1,2,4,5)
for($r=0;$r -lt 10;$r++){
    for($x=0;$x -lt 9;$x++){
        $y=9-$r;$active+=@([ordered]@{x=$x;y=$y})
        if($r -ge 1 -and $x -lt $r){$boxes+=@([ordered]@{x=$x;y=$y;family='ghostbox';hp=1});continue}
        $cleared+=@([ordered]@{x=$x;y=$y})
        $key="$r,$x";if($powerAt.ContainsKey($key)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powerAt[$key]})}
        else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
    }
}
if($active.Count -ne 90 -or $boxes.Count -ne 45 -or $cleared.Count -ne 45 -or $powers.Count -ne 6 -or $tiles.Count -ne 39){throw 'Level 33 candidate inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review345 reference-informed Level 33 Spirit Box and Soil candidate; not active'
SetField 'columns' 9
SetField 'rows' 10
SetField 'cellOccupancy' 'One tile, power or Spirit Box per active cell; Soil underlays the 45 Spirit Box positions.'
SetField 'soilMode' $true
SetField 'soilStartsBare' $false
SetField 'ghostReleaseLimitPerTurn' 10
SetField 'activeCells' $active
SetField 'coveredFloorCells' $cleared
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' $boxes
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58333
SetField 'spawnPoints' @(0..8|ForEach-Object{[ordered]@{x=$_;y=9}})
SetField 'deliveryExits' @()
SetField 'movesProposal' 20
SetField 'goals' @([ordered]@{family='ghost';count=100},[ordered]@{family='floor';count=45})
SetField 'familiesPresent' @('ghostbox','soil')
SetField 'introducedFamilies' @()
SetField 'introduces' ''
SetField 'introducesVariant' 'spirit_boxes_over_soil'
SetField 'targetTypeCount' 2
SetField 'difficultyIntent' 'Release 100 spirits while opening the triangular Soil zone under Spirit Boxes.'
SetField 'lesson' 'Hit the Spirit Boxes and clear the Soil beneath them.'
SetField 'introductionTitle' 'Free the spirits'
SetField 'introductionInstruction' 'Hit Spirit Boxes to release spirits. Match on or hit the soil to clear it.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=90;spiritBoxes=45;soilCells=45;ghostGoal=100})
SetField 'integrationNotes' @(
    'Native Level 33 starts with 9x10/90 cells, 20 moves, 45 triangular Spirit Boxes over Soil, 100 spirits, five Sky Drop bodies and a resting TNT.',
    'This candidate preserves the geometry, count and power-body positions; opening powers are authored without event timing or inventory debit.',
    'Level 33 permits ten Spirit Box releases per accepted action, matching the observed native first move; other levels retain their six-release rule. Human difficulty and exact native box-contact semantics remain unverified.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW345_NOT_HUMAN_VALIDATED';scope='Native 18-action assisted clear; local model and device testing required.'})
SetField 'validation' ([ordered]@{status='REVIEW345_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
$metaTemplate=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level32_SoilBars344.json.meta'))
[IO.File]::WriteAllText($target+'.meta',$metaTemplate.Replace('a14d7dff3d64404f8a80f73ec7440344','a14d7dff3d64404f8a80f73ec7450345'),[Text.UTF8Encoding]::new($false))
Write-Output $target
