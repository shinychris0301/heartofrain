$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L031.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level31_Soil343.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@();$soil=@();$cleared=@();$tiles=@();$powers=@()
$powerAt=@{'0,4'=11;'3,4'=11;'3,8'=16;'7,6'=11;'8,4'=11}
$colors=@(1,2,4,5)
for($r=0;$r -lt 9;$r++){
    for($x=0;$x -lt 9;$x++){
        $width=if($r -in @(0,8)){5}elseif($r -in @(1,7)){7}else{9}
        $left=(9-$width)/2
        if($x -lt $left -or $x -ge $left+$width){continue}
        $y=8-$r;$active+=@([ordered]@{x=$x;y=$y})
        $onSoil=($r -in @(1,7) -and $x -ge 2 -and $x -le 6) -or ($r -ge 2 -and $r -le 6 -and $x -ge 1 -and $x -le 7)
        if($onSoil){$soil+=@([ordered]@{x=$x;y=$y})}else{$cleared+=@([ordered]@{x=$x;y=$y})}
        $key="$r,$x";if($powerAt.ContainsKey($key)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powerAt[$key]})}
        else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
    }
}
if($active.Count -ne 69 -or $soil.Count -ne 45 -or $cleared.Count -ne 24 -or $powers.Count -ne 5 -or $tiles.Count -ne 64){throw 'Level 31 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review343 reference-informed Level 31 Soil candidate; not active'
SetField 'columns' 9
SetField 'rows' 9
SetField 'soilMode' $true
SetField 'activeCells' $active
SetField 'coveredFloorCells' $cleared
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58331
SetField 'spawnPoints' @(
    [ordered]@{x=0;y=6};[ordered]@{x=1;y=7}
    2..6|ForEach-Object{[ordered]@{x=$_;y=8}}
    [ordered]@{x=7;y=7};[ordered]@{x=8;y=6}
)
SetField 'deliveryExits' @()
SetField 'movesProposal' 17
SetField 'goals' @([ordered]@{family='floor';count=45})
SetField 'familiesPresent' @('soil')
SetField 'introducedFamilies' @('soil')
SetField 'introduces' 'soil'
SetField 'introducesVariant' 'soil'
SetField 'targetTypeCount' 1
SetField 'difficultyIntent' 'First fixed-soil underlay tutorial; clear marked cells with matches or power contacts.'
SetField 'lesson' 'Make matches on the marked soil to clear it.'
SetField 'introductionTitle' 'Clear the soil'
SetField 'introductionInstruction' 'Make matches on the marked soil, or hit it with power-ups, to clear it.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=69;soilCells=45;coveragePercent=65.22;coverageCapPercent=70.0})
SetField 'integrationNotes' @(
    'Native Level 31 starts with 9x9/69 active cells, 17 moves and 45 Soil cells. This candidate retains those counts and the 5/7/9/9/9/9/9/7/5 mask.',
    'The native five Sky Drop bodies appear after a separate tutorial; five level-specific opening Seekers are a no-inventory adaptation, not exact event timing or power-up identity.',
    'Soil clears only on matched or power-contacted cells. It does not spread like earlier covered-floor levels. Human difficulty is not yet validated.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW343_NOT_HUMAN_VALIDATED';scope='Native assisted clear; local model and device testing required.'})
SetField 'validation' ([ordered]@{status='REVIEW343_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
$metaTemplate=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level30_LaserCabinet342.json.meta'))
[IO.File]::WriteAllText($target+'.meta',$metaTemplate.Replace('782ce84313c14af49871a6082eb34240','a14d7dff3d64404f8a80f73ec7430331'),[Text.UTF8Encoding]::new($false))
Write-Output $target
