$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L024.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level24_GhostCabinets334.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$holes=@((0..1|ForEach-Object {$x=$_;4..5|ForEach-Object {[ordered]@{x=$x;y=$_}}})+
    (4..5|ForEach-Object {$x=$_;0..1|ForEach-Object {[ordered]@{x=$x;y=$_}}}))
$holeKeys=@{};foreach($p in $holes){$holeKeys["$($p.x),$($p.y)"]=$true}
$active=@(for($y=0;$y -lt 10;$y++){for($x=0;$x -lt 9;$x++){if($holeKeys.ContainsKey("$x,$y")){continue};[ordered]@{x=$x;y=$y}}})
$ghosts=@(for($y=0;$y -lt 4;$y++){for($x=0;$x -lt 4;$x++){[ordered]@{x=$x;y=$y;family='ghostbox';hp=1}}})
$cabinets=@(
    [ordered]@{x=0;y=8;family='cabinet';hp=5},
    [ordered]@{x=0;y=6;family='cabinet';hp=5},[ordered]@{x=2;y=6;family='cabinet';hp=5},
    [ordered]@{x=2;y=4;family='cabinet';hp=5},[ordered]@{x=4;y=4;family='cabinet';hp=5},
    [ordered]@{x=4;y=2;family='cabinet';hp=5},[ordered]@{x=6;y=2;family='cabinet';hp=5},
    [ordered]@{x=6;y=0;family='cabinet';hp=5})
# Colors map to HOTR's green=1, red=2, blue=4, sun=5.
$rows=@{
    9=@{2=2;3=2;4=4;5=5;6=5;7=1;8=4};
    8=@{2=1;3=2;4=2;5=5;6=1;7=4;8=5};
    7=@{4=5;5=4;6=1;7=2;8=4};
    6=@{4=1;5=1;6=5;7=2;8=1};
    5=@{6=2;7=4;8=2};
    4=@{6=2;7=4;8=5};
    3=@{8=1};2=@{8=4};1=@{8=2};0=@{8=5}
}
$tiles=@(foreach($y in 0..9){foreach($x in @($rows[$y].Keys|Sort-Object)){[ordered]@{x=[int]$x;y=$y;color=[int]$rows[$y][$x]}}})
$occupied=@{};foreach($p in $ghosts+$tiles){$occupied["$($p.x),$($p.y)"]=$true}
foreach($p in $cabinets){foreach($dx in 0..1){foreach($dy in 0..1){$key="$($p.x+$dx),$($p.y+$dy)";if($occupied.ContainsKey($key)){throw "Overlapping cabinet $key"};$occupied[$key]=$true}}}
if($active.Count -ne 82 -or $ghosts.Count -ne 16 -or $cabinets.Count -ne 8 -or $tiles.Count -ne 34 -or
   $occupied.Count -ne $active.Count){throw 'Unexpected opening occupancy'}
foreach($p in $active){if(-not $occupied.ContainsKey("$($p.x),$($p.y)")){throw "Unfilled opening $($p.x),$($p.y)"}}
SetField 'schemaVersion' 5
SetField 'revision' 'Review334 isolated reference-informed Level 24 candidate; not active'
SetField 'targetTypeCount' 2
SetField 'metrics' ([ordered]@{
    status='REFERENCE_ADAPTED_CANDIDATE';activeCells=82;occupiedObstacleCells=48
    coveragePercent=58.54;coverageCapPercent=60.0
})
SetField 'integrationNotes' @(
    'Native Level 24 opening has eight columns and 72 active slots; this board adds a playable ninth column to follow the approved HOTR width.',
    'The 16 Spirit Boxes, eight 2x2 cabinets, two cutouts, and native 32-move opening are retained. Board surface is generated from the active cells.',
    'A deterministic solver win is a functional gate, not a natural-play difficulty rating.'
)
SetField 'columns' 9
SetField 'rows' 10
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'obstacles' @($ghosts+$cabinets)
SetField 'coveredFloorCells' @()
SetField 'initialPowerUps' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58224
SetField 'spawnPoints' @((0..8|ForEach-Object {[ordered]@{x=$_;y=9}})+(0..1|ForEach-Object {[ordered]@{x=$_;y=3}}))
SetField 'deliveryExits' @()
SetField 'movesProposal' 32
SetField 'goals' @([ordered]@{family='ghost';count=40},[ordered]@{family='rainlight';count=32})
SetField 'familiesPresent' @('ghostbox','cabinet')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'difficultyIntent' 'Dense spirit and cabinet board with a right-side matching lane'
SetField 'lesson' 'Match beside the cabinets and Spirit Boxes, then use created powers to reach the lower bank.'
SetField 'balancePass' ([ordered]@{status='REVIEW334_NOT_VALIDATED';scope='Observed 8x10/72 board adapted to approved 9-column rule; no human balance claim.'})
SetField 'validation' ([ordered]@{status='REVIEW334_NOT_VALIDATED'})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 2
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
