$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L034.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level34_CrateCabinetSoil348.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
function SetField([string]$name,$value){$level|Add-Member -NotePropertyName $name -NotePropertyValue $value -Force}
$active=@();$cleared=@();$tiles=@();$powers=@();$obstacles=@()
$powerAt=@{'0,3'=11;'3,0'=16;'3,2'=11;'4,2'=16;'4,3'=11}
$colors=@(1,2,4,5)
for($r=0;$r -lt 10;$r++){
    for($x=0;$x -lt 9;$x++){
        if(($r -eq 5 -and $x -lt 3) -or ($r -ge 6 -and $x -lt 3)){continue}
        $y=9-$r;$active+=@([ordered]@{x=$x;y=$y})
        if($r -ge 6){continue} # Six 2x2 cabinets occupy the lower four rows.
        $cleared+=@([ordered]@{x=$x;y=$y})
        if($x -ge 5){$obstacles+=@([ordered]@{x=$x;y=$y;family='crate';hp=1});continue}
        $key="$r,$x";if($powerAt.ContainsKey($key)){$powers+=@([ordered]@{x=$x;y=$y;kind=$powerAt[$key]})}
        else{$tiles+=@([ordered]@{x=$x;y=$y;color=$colors[($x+2*$r)%4]})}
    }
}
foreach($y in @(0,2)){foreach($x in @(3,5,7)){$obstacles+=@([ordered]@{x=$x;y=$y;family='cabinet';hp=5})}}
if($active.Count -ne 75 -or $cleared.Count -ne 51 -or $powers.Count -ne 5 -or
   $tiles.Count -ne 22 -or @($obstacles|Where-Object family -eq 'crate').Count -ne 24 -or
   @($obstacles|Where-Object family -eq 'cabinet').Count -ne 6){throw "Level 34 candidate inventory differs active=$($active.Count) cleared=$($cleared.Count) powers=$($powers.Count) tiles=$($tiles.Count) crates=$(@($obstacles|Where-Object family -eq 'crate').Count) cabinets=$(@($obstacles|Where-Object family -eq 'cabinet').Count)"}
SetField 'schemaVersion' 5
SetField 'revision' 'Review348 reference-informed Level 34 crate, cabinet and Soil candidate; not active'
SetField 'columns' 9
SetField 'rows' 10
SetField 'cellOccupancy' 'One gem, power, crate or cabinet section per active cell; Soil underlays the 24 cabinet sections.'
SetField 'soilMode' $true
SetField 'soilStartsBare' $false
SetField 'activeCells' $active
SetField 'coveredFloorCells' $cleared
SetField 'initialTiles' $tiles
SetField 'initialPowerUps' $powers
SetField 'obstacles' $obstacles
SetField 'activeColors' $colors
SetField 'tileSeed' 58334
SetField 'spawnPoints' @(0..8|ForEach-Object{[ordered]@{x=$_;y=9}})
SetField 'deliveryExits' @()
SetField 'movesProposal' 26
SetField 'goals' @([ordered]@{family='rainlight';count=24},[ordered]@{family='crate';count=24},[ordered]@{family='floor';count=24})
SetField 'familiesPresent' @('cabinet','crate','soil')
SetField 'introducedFamilies' @()
SetField 'introduces' ''
SetField 'introducesVariant' 'cabinet_soil_below_crates'
SetField 'targetTypeCount' 3
SetField 'difficultyIntent' 'Clear the wood bank, release 24 rainlights from six cabinets, then uncover 24 Soil cells.'
SetField 'lesson' 'Power through crates; open cabinets and clean the revealed soil.'
SetField 'introductionTitle' 'Clear the waterway'
SetField 'introductionInstruction' 'Break crates and open cabinets. Clear soil once its covering obstacle is gone.'
SetField 'metrics' ([ordered]@{status='REFERENCE_ADAPTED_CANDIDATE';activeCells=75;crates=24;cabinets=6;soilCells=24})
SetField 'integrationNotes' @(
    'Native Level 34 uses 8x10/68 cells, 26 moves, 24 crates, six 2x2 shutters, 24 bulbs, 24 concealed Soil targets and five Sky Drop bodies.',
    'This candidate adds a fifth upper tile column and two feed cells above the left cabinets to satisfy the approved nine-column board and keep their refill path, while preserving obstacle and target counts.',
    'Soil is inferred beneath the cabinet footprint because native checkpoints keep Soil at 24 after all 24 crates are gone; exact native placement is not visible.',
    'Sky Drop bodies are authored as five opening Seekers without event timing or inventory debit. Human difficulty remains unverified.'
)
SetField 'balancePass' ([ordered]@{status='REVIEW348_NOT_HUMAN_VALIDATED';scope='Native 25-action assisted clear; local model and device tests required.'})
SetField 'validation' ([ordered]@{status='REVIEW348_NOT_VALIDATED'})
SetField 'mossRegrowth' ([ordered]@{enabled=$false;interval=2;limit=0})
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $true
SetField 'cabinetHitLimitPerTurn' 0
SetField 'ghostReleaseLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target,(ConvertTo-Json -InputObject $level -Depth 30)+"`n",[Text.UTF8Encoding]::new($false))
$template=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level33_SpiritSoil345.json.meta'))
[IO.File]::WriteAllText($target+'.meta',$template.Replace('a14d7dff3d64404f8a80f73ec7450345','a14d7dff3d64404f8a80f73ec7480348'),[Text.UTF8Encoding]::new($false))
Write-Output $target
