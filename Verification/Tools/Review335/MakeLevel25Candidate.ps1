$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L025.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level25_SmallSafeVioletFloor335.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@(for($y=0;$y -lt 11;$y++){
    for($x=0;$x -lt 9;$x++){
        if(($y -ge 7 -and $x -le 4) -or $x -ge 5 -or ($y -le 3 -and $x -ge 1 -and $x -le 4)){
            [ordered]@{x=$x;y=$y}
        }
    }
})
$violets=@(for($y=0;$y -lt 11;$y++){for($x=5;$x -lt 9;$x++){[ordered]@{x=$x;y=$y;family='violet';hp=1}}})
$colorRows=@{
    10=@(4,4,1,5,4);9=@(1,1,4,1,4);8=@(2,4,4,5,2);7=@(5,1,2,2,4)
}
$tiles=@(foreach($y in 7..10){for($x=0;$x -le 4;$x++){[ordered]@{x=$x;y=$y;color=$colorRows[$y][$x]}}})
$floor=@(for($y=0;$y -le 1;$y++){for($x=1;$x -le 4;$x++){[ordered]@{x=$x;y=$y}}})
if($active.Count -ne 80 -or $violets.Count -ne 44 -or $tiles.Count -ne 20 -or $floor.Count -ne 8){throw 'Level 25 opening inventory differs'}
SetField 'schemaVersion' 5
SetField 'revision' 'Review335 isolated reference-informed Level 25 candidate; not active'
SetField 'columns' 9
SetField 'rows' 11
SetField 'activeCells' $active
SetField 'initialTiles' $tiles
SetField 'obstacles' @($violets+@([ordered]@{x=1;y=0;family='safe';hp=12;color=4;safeWidth=4;safeCoinCount=8}))
SetField 'initialPowerUps' @()
SetField 'activeColors' @(1,2,4,5)
SetField 'tileSeed' 58225
SetField 'spawnPoints' @((0..8|ForEach-Object {[ordered]@{x=$_;y=10}})+(1..4|ForEach-Object {[ordered]@{x=$_;y=3}}))
SetField 'deliveryExits' @()
SetField 'coveredFloorCells' $floor
SetField 'safeRevealGhostCells' @()
SetField 'movesProposal' 38
SetField 'goals' @([ordered]@{family='coin';count=8},[ordered]@{family='rainlight';count=8},[ordered]@{family='violet';count=44},[ordered]@{family='floor';count=72})
SetField 'familiesPresent' @('safe','violet','cabinet','coin')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'targetTypeCount' 4
SetField 'difficultyIntent' 'Small three-phase Safe with a violet bank and covered floor'
SetField 'lesson' 'Clear blue, yellow and green tiles to open the Safe; then collect its coins and cabinet lights.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=80;occupiedObstacleCells=60;coveragePercent=75.0;coverageCapPercent=75.0})
SetField 'integrationNotes' @(
    'Retains the observed 9x11/80-cell outline, 44-violet right bank, 4x4 Safe at the lower left, 38-move budget, and four opening goal counts.',
    'The reference shows a blue-12 first phase and green-10 last phase. Yellow-10 is a local proposal because the untouched yellow quota is not visible.',
    'The Safe reveals eight coins and two 2x2 cabinets. Eight initial covered-floor cells sit under the sealed bottom two rows; their exact reference positions are not observable.',
    'A deterministic solver win is a functional gate, not a natural-play difficulty rating.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW335_NOT_HUMAN_VALIDATED';scope='Native reference opening and staged run; no human balance claim.'})
SetField 'validation' ([ordered]@{status='REVIEW335_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $false
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output $target
