$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L030.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level30_LaserCabinet342.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@(for($r=0;$r -lt 10;$r++){for($x=0;$x -lt 9;$x++){if($r -in @(0,9) -and $x -ge 7){continue};[ordered]@{x=$x;y=9-$r}}})
$cabinets=@(foreach($r in @(1,3,5,7)){[ordered]@{x=7;y=8-$r;family='cabinet';hp=5;footprint=[ordered]@{width=2;height=2}}})
$lasers=@(
    [ordered]@{x=6;y=6;family='laser';hp=3;footprint=[ordered]@{width=1;height=2}}
    [ordered]@{x=6;y=2;family='laser';hp=3;footprint=[ordered]@{width=1;height=2}}
)
$occupied=@{};foreach($o in @($cabinets)+@($lasers)){
    $width=if($o.family -eq 'cabinet'){2}else{1}
    foreach($dy in 0..1){foreach($dx in 0..($width-1)){
        $key="$($o.x+$dx),$($o.y+$dy)";if($occupied.ContainsKey($key)){throw "Obstacle overlap at $key"};$occupied[$key]=$true
    }}
}
$powersAt=@{'0,1'=11;'1,4'=11;'3,2'=11;'5,3'=16;'8,4'=11}
$colors=@(1,2,4,5)
$tiles=@();$powers=@()
for($r=0;$r -lt 10;$r++){for($x=0;$x -lt 9;$x++){
    $y=9-$r;$key="$x,$y";if(($r -in @(0,9) -and $x -ge 7) -or $occupied.ContainsKey($key)){continue}
    $powerKey="$r,$x";if($powersAt.ContainsKey($powerKey)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powersAt[$powerKey]})}
    else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
}}
if($active.Count -ne 86 -or $cabinets.Count -ne 4 -or $lasers.Count -ne 2 -or $occupied.Count -ne 20 -or $powers.Count -ne 5 -or $tiles.Count -ne 61){throw 'Level 30 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review342 reference-informed Level 30 Laser candidate; not active'
SetField 'columns' 9
SetField 'rows' 10
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' (@($cabinets)+@($lasers))
SetField 'coveredFloorCells' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58230
SetField 'spawnPoints' @(
    0..6|ForEach-Object{[ordered]@{x=$_;y=9}}
    7..8|ForEach-Object{[ordered]@{x=$_;y=8}}
)
SetField 'deliveryExits' @()
SetField 'movesProposal' 30
SetField 'goals' @([ordered]@{family='rainlight';count=16},[ordered]@{family='laser';count=2})
SetField 'familiesPresent' @('cabinet','laser')
SetField 'introducedFamilies' @('laser')
SetField 'introduces' 'laser'
SetField 'introducesVariant' 'laser_3'
SetField 'targetTypeCount' 2
SetField 'difficultyIntent' 'Two three-hit Laser locks beside four shutter cabinets'
SetField 'lesson' 'Use power-ups to break each Laser lock three times while opening the four cabinets.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=86;occupiedObstacleCells=20;coveragePercent=23.26;coverageCapPercent=70.0})
SetField 'integrationNotes' @(
    'The retained native Level 30 opening has an 8x10/76-cell board, 30 moves, two vertical two-cell Lasers, four two-by-two Shutters, 16 bulbs and two Laser goals. This adds one column to satisfy the app nine-column rule.',
    'The native guided Rocket swaps and delayed Sky Drop event are not implemented. Five level-specific Seekers are an opening grant without inventory debit; this is not exact event timing.',
    'The Laser is a new original three-hit, power-only obstacle with staged art. Human difficulty and exact reference timing remain unverified.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW342_NOT_HUMAN_VALIDATED';scope='Reference assisted clear; local model and device testing required.'})
SetField 'validation' ([ordered]@{status='REVIEW342_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
