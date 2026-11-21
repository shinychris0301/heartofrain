$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L023.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level23_VioletCabinetFloor333.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@(for($y=0;$y -lt 10;$y++){for($x=0;$x -lt 9;$x++){if(($y -eq 0 -or $y -eq 9) -and $x -ge 5){continue};[ordered]@{x=$x;y=$y}}})
$violets=@(for($y=0;$y -lt 10;$y++){for($x=1;$x -le 4;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=1}}})
$cabinets=@(
    [ordered]@{x=5;y=7;family='cabinet';hp=5},[ordered]@{x=7;y=7;family='cabinet';hp=5},
    [ordered]@{x=5;y=5;family='cabinet';hp=5},[ordered]@{x=5;y=3;family='cabinet';hp=5},
    [ordered]@{x=5;y=1;family='cabinet';hp=5},[ordered]@{x=7;y=1;family='cabinet';hp=5})
$covered=@(for($y=3;$y -le 6;$y++){for($x=7;$x -le 8;$x++){[ordered]@{x=$x;y=$y}}})
$colorByTop=@(1,1,2,1,2,2,1,2,1,1)
$tiles=@(for($y=0;$y -lt 10;$y++){[ordered]@{x=0;y=$y;color=$colorByTop[9-$y]}})
SetField 'schemaVersion' 5
SetField 'revision' 'Review333 isolated reference-informed Level 23 candidate; not active'
SetField 'columns' 9
SetField 'rows' 10
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'obstacles' @($violets+$cabinets)
SetField 'coveredFloorCells' $covered
SetField 'initialPowerUps' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58223
SetField 'spawnPoints' @(
    for($x=0;$x -lt 5;$x++){[ordered]@{x=$x;y=9}}
    for($x=5;$x -lt 9;$x++){[ordered]@{x=$x;y=8}}
)
SetField 'deliveryExits' @()
SetField 'movesProposal' 34
SetField 'goals' @([ordered]@{family='rainlight';count=24},[ordered]@{family='violet';count=40},[ordered]@{family='floor';count=74})
SetField 'familiesPresent' @('violet','cabinet','floor')
SetField 'introducedFamilies' @()
SetField 'introduces' 'freeOpeningAxe'
SetField 'difficultyIntent' 'Dense three-goal field with a one-time free column clear'
SetField 'lesson' 'Use the free Axe to open the violet bank, then uncover the rain floor and open six cabinets.'
SetField 'balancePass' ([ordered]@{status='REVIEW333_NOT_VALIDATED';scope='Reference geometry, counters and visible opening only; HOTR floor and Axe are adaptations.'})
SetField 'validation' ([ordered]@{status='REVIEW333_NOT_VALIDATED'})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 2
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $true
SetField 'freeOpeningAxeColumn' 2
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
if($active.Count -ne 82 -or $violets.Count -ne 40 -or $cabinets.Count -ne 6 -or $covered.Count -ne 8){throw 'Unexpected opening counts'}
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
