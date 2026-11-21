$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L029.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level29_CabinetBulbs341.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@(for($r=0;$r -lt 11;$r++){for($x=0;$x -lt 9;$x++){if($r -eq 0 -and $x -notin @(2,3,4,5,6)){continue};[ordered]@{x=$x;y=10-$r}}})
$cabinets=@(
    foreach($r in @(1,3)){foreach($x in @(0,6)){[ordered]@{x=$x;y=9-$r;family='cabinet';hp=5;footprint=[ordered]@{width=2;height=2}}}}
    foreach($r in @(5,7,9)){foreach($x in @(0,2,4,6)){[ordered]@{x=$x;y=9-$r;family='cabinet';hp=5;footprint=[ordered]@{width=2;height=2}}}}
)
$occupied=@{};foreach($cab in $cabinets){foreach($dy in 0..1){foreach($dx in 0..1){$key="$($cab.x+$dx),$($cab.y+$dy)";if($occupied.ContainsKey($key)){throw "Cabinet overlap at $key"};$occupied[$key]=$true}}}
$powerPositions=@{'0,2'=11;'0,5'=16;'1,3'=11;'2,4'=11;'3,5'=11}
$colors=@(1,2,4,5)
$tiles=@();$powers=@()
for($r=0;$r -lt 11;$r++){for($x=0;$x -lt 9;$x++){
    $y=10-$r;$key="$x,$y";if($r -eq 0 -and $x -notin @(2,3,4,5,6) -or $occupied.ContainsKey($key)){continue}
    $powerKey="$r,$x";if($powerPositions.ContainsKey($powerKey)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powerPositions[$powerKey]})}
    else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
}}
if($active.Count -ne 95 -or $cabinets.Count -ne 16 -or $occupied.Count -ne 64 -or $powers.Count -ne 5 -or $tiles.Count -ne 26){throw 'Level 29 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review341 reference-informed Level 29 candidate; not active'
SetField 'columns' 9
SetField 'rows' 11
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' $cabinets
SetField 'coveredFloorCells' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58229
SetField 'spawnPoints' @(
    0..1|ForEach-Object{[ordered]@{x=$_;y=9}}
    2..6|ForEach-Object{[ordered]@{x=$_;y=10}}
    7..8|ForEach-Object{[ordered]@{x=$_;y=9}}
)
SetField 'deliveryExits' @()
SetField 'movesProposal' 35
SetField 'goals' @([ordered]@{family='rainlight';count=64})
SetField 'familiesPresent' @('cabinet')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'introducesVariant' $null
SetField 'targetTypeCount' 1
SetField 'difficultyIntent' 'Cabinet bank with top corridor and one-column side feed'
SetField 'lesson' 'Match beside the shutter cabinets or use Seekers to reveal all 64 rainlights.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=95;occupiedObstacleCells=64;coveragePercent=67.37;coverageCapPercent=70.0})
SetField 'integrationNotes' @(
    'The retained native Level 29 opening has an 8x11/84-cell board, 35 moves, 16 two-by-two Shutters and a 64-bulb goal. This adapts the layout to the approved nine-column rule with 95 active cells.',
    'The native repeated free Magic Book and Sky Drop eligibility are not implemented. Five level-specific opening Seekers are granted without inventory debit as an event-style adaptation.',
    'All 16 cabinets use the existing five-stage HOTR cabinet mechanic. The exact reference shutter hit sequence and human difficulty are unverified.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW341_NOT_HUMAN_VALIDATED';scope='One reference assisted clear; local model and device testing required.'})
SetField 'validation' ([ordered]@{status='REVIEW341_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
