$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L028.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level28_EmeraldCrateFloor340.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$rowWidths=@(2,8,7,9,9,9,9,7,8,2)
$active=@(for($r=0;$r -lt 10;$r++){for($x=0;$x -lt $rowWidths[$r];$x++){[ordered]@{x=$x;y=9-$r}}})
$barLengths=@(6,5,4,4,4,4,5,6)
$emeralds=@(for($r=1;$r -le 8;$r++){[ordered]@{x=2;y=9-$r;family='emerald';hp=$barLengths[$r-1];horizontal=$true}})
$crates=@(for($r=3;$r -le 6;$r++){foreach($x in 6..8){if($r -in @(4,5) -and $x -eq 7){continue};[ordered]@{x=$x;y=9-$r;family='crate';hp=1}}})
$seekerKinds=@{ '2,1'=11;'6,1'=16;'7,0'=11;'8,0'=11;'9,1'=11 }
$colorRows=@(
    @(1,1),@(5,1),@(1,2),@(4,4),@(5,4),@(2,2),@(2,4),@(1,2),@(1,1),@(2,4)
)
$tiles=@();$powers=@()
for($r=0;$r -lt 10;$r++){for($x=0;$x -lt 2;$x++){
    $key="$r,$x";if($seekerKinds.ContainsKey($key)){$powers+=@([ordered]@{x=$x;y=9-$r;kind=$seekerKinds[$key]})}
    else{$tiles+=@([ordered]@{x=$x;y=9-$r;color=$colorRows[$r][$x]})}
}}
$floor=@([ordered]@{x=7;y=5},[ordered]@{x=7;y=4})
$occupied=@{};foreach($o in $tiles+$powers+$crates){$key="$($o.x),$($o.y)";if($occupied.ContainsKey($key)){throw "Overlap at $key"};$occupied[$key]=$true}
foreach($o in $emeralds){for($x=2;$x -lt 2+$o.hp;$x++){$key="$x,$($o.y)";if($occupied.ContainsKey($key)){throw "Overlap at $key"};$occupied[$key]=$true}}
if($active.Count -ne 70 -or $emeralds.Count -ne 8 -or $crates.Count -ne 10 -or $powers.Count -ne 5 -or $tiles.Count -ne 15 -or $occupied.Count -ne 68){throw 'Level 28 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review340 reference-informed Level 28 candidate; not active'
SetField 'columns' 9
SetField 'rows' 10
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' @($emeralds+$crates)
SetField 'coveredFloorCells' $floor
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58228
SetField 'spawnPoints' @(
    0..1|ForEach-Object{[ordered]@{x=$_;y=9}}
    2..7|ForEach-Object{[ordered]@{x=$_;y=8}}
    [ordered]@{x=8;y=6}
)
SetField 'deliveryExits' @()
SetField 'movesProposal' 26
SetField 'goals' @([ordered]@{family='emerald';count=8},[ordered]@{family='crate';count=10},[ordered]@{family='floor';count=68})
SetField 'familiesPresent' @('emerald','crate')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'introducesVariant' $null
SetField 'targetTypeCount' 3
SetField 'difficultyIntent' 'Event-style seekers open horizontal Emerald bars before the crate ring and floor spread'
SetField 'lesson' 'Use the opening Seekers to retract the Emerald bars, then clear crates and spread the rainlight floor.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=70;occupiedObstacleCells=48;coveragePercent=68.57;coverageCapPercent=70.0})
SetField 'integrationNotes' @(
    'The retained native Level 28 opening has 9 columns, 10 rows, 70 active cells, 26 moves, 8 horizontal Emeralds, 10 Crates, 68 uncovered floor cells and five Sky Drop flyers.',
    'HOTR has no Sky Drop event. This candidate grants four Rain Seekers and one Golden Seeker on this opening board without consuming inventory; the event eligibility rule is not reproduced.',
    'The native 26-move attempt used an owned Cannon. The local 26-move budget is provisional until unaided human playtest; Emerald hit behavior and syrup spread use HOTR rules.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW340_NOT_HUMAN_VALIDATED';scope='One reference assisted clear; local deterministic model and device test required.'})
SetField 'validation' ([ordered]@{status='REVIEW340_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $true
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
