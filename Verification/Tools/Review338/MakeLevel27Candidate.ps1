$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L027.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level27_SpiritViolet338.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@(for($y=0;$y -lt 11;$y++){for($x=0;$x -lt 9;$x++){[ordered]@{x=$x;y=$y}}})
$boxes=@(for($y=8;$y -le 10;$y++){for($x=0;$x -lt 9;$x++){if(($x+$y)%2 -eq 0){[ordered]@{x=$x;y=$y;family='ghostbox';hp=1}}}})
$violets=@(for($y=2;$y -le 7;$y++){for($x=0;$x -lt 9;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=1}}})
$bottom=@{1=@(5,5,4,5,4,1,4,1,1);0=@(2,1,4,2,4,5,5,2,4)}
$tiles=@(
    for($y=0;$y -le 1;$y++){for($x=0;$x -lt 9;$x++){[ordered]@{x=$x;y=$y;color=$bottom[$y][$x]}}}
    for($y=8;$y -le 10;$y++){for($x=0;$x -lt 9;$x++){if(($x+$y)%2 -ne 0){[ordered]@{x=$x;y=$y;color=2}}}}
)
if($active.Count -ne 99 -or $boxes.Count -ne 14 -or $violets.Count -ne 54 -or $tiles.Count -ne 31){throw 'Level 27 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review338 reference-informed Level 27 candidate; not active'
SetField 'columns' 9
SetField 'rows' 11
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' @()
SetField 'obstacles' @($boxes+$violets)
SetField 'coveredFloorCells' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58227
SetField 'spawnPoints' @(0..8|ForEach-Object {[ordered]@{x=$_;y=10}})
SetField 'deliveryExits' @()
SetField 'movesProposal' 21
SetField 'goals' @([ordered]@{family='ghost';count=45},[ordered]@{family='violet';count=54})
SetField 'familiesPresent' @('ghostbox','violet')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'targetTypeCount' 2
SetField 'difficultyIntent' 'Three Spirit Box rows over six violet rows with a small matching runway'
SetField 'lesson' 'Use matches and created powers to clear the violet bank and release spirits from the boxes.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=99;occupiedObstacleCells=68;coveragePercent=68.69;coverageCapPercent=70.0})
SetField 'integrationNotes' @(
    'The native opening has a full 9x11 board, 14 alternating Spirit Boxes in the top three rows, 54 violets in the middle six rows, and 45 Ghost/54 Violet targets.',
    'The native attempt used a 900-coin Continue after its 16 opening moves. This candidate offers 21 moves to keep the board clearable without a purchase; human balance remains unverified.',
    'Bottom two rows reproduce the visible color placement. Spawn/refill and Ghost Box contact timing are local model adaptations.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW338_NOT_HUMAN_VALIDATED';scope='One native assisted completion and a screenshot-guided opening; no human difficulty claim.'})
SetField 'validation' ([ordered]@{status='REVIEW338_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
