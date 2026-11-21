$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$target = Join-Path $root 'Verification\Campaign\Review321\C01_L015_Candidate.json'
$random = [System.Random]::new(321015)
$colors = @(1,2,4,5)
$active = [System.Collections.Generic.List[object]]::new()
$crates = [System.Collections.Generic.List[object]]::new()
$tiles = [System.Collections.Generic.List[object]]::new()
$blocked = [System.Collections.Generic.HashSet[string]]::new()
$paint = @{}
for($y=0;$y -le 10;$y++) {
    $width = if($y -lt 5){7}else{9}
    for($x=0;$x -lt $width;$x++) { $active.Add(@{x=$x;y=$y}) }
}
for($y=5;$y -le 10;$y++) {
    for($x=0;$x -lt (12-$y);$x++) {
        $crates.Add(@{x=$x;y=$y;family='crate';hp=1})
        [void]$blocked.Add("$x,$y")
    }
}
for($y=10;$y -ge 5;$y--) {
    for($x=0;$x -lt 9;$x++) {
        if($blocked.Contains("$x,$y")){continue}
        $choices = @($colors | Sort-Object { $random.Next() })
        $chosen = $null
        foreach($color in $choices) {
            if($paint["$($x-1),$y"] -eq $color -and $paint["$($x-2),$y"] -eq $color){continue}
            if($paint["$x,$($y+1)"] -eq $color -and $paint["$x,$($y+2)"] -eq $color){continue}
            $chosen = $color;break
        }
        if($null -eq $chosen){throw "No nonmatching color at $x,$y"}
        $paint["$x,$y"]=$chosen
        $tiles.Add(@{x=$x;y=$y;color=$chosen})
    }
}
if($active.Count -ne 89 -or $crates.Count -ne 27 -or $tiles.Count -ne 27){throw 'Opening geometry mismatch'}
$spawns = @(for($x=0;$x -lt 9;$x++){@{x=$x;y=10}})
$floor = @(for($x=1;$x -le 5;$x++){@{x=$x;y=0}})
$obstacles = @(@{x=0;y=0;family='safe';hp=20;color=2;safeWidth=7;safeCoinCount=20;safeRevealEmeralds=$true}) + $crates.ToArray()
$level = [ordered]@{
    schemaVersion=4;revision='Review321 reference-informed vault candidate'
    id='C01_L015';chapter=1;levelInChapter=15;globalLevel=15;name='Stone Steps';storyBeat='Remove broken masonry'
    columns=9;rows=11;coordinateSystem='bottom_left_y_up';movesProposal=35;tileSeed=36015
    activeColors=$colors;activeCells=$active.ToArray();spawnPoints=$spawns;deliveryExits=@();coveredFloorCells=$floor
    initialTiles=$tiles.ToArray();obstacles=$obstacles
    goals=@(@{family='emerald';count=3},@{family='coin';count=20},@{family='crate';count=27},@{family='floor';count=84})
}
New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
[System.IO.File]::WriteAllText($target,($level | ConvertTo-Json -Depth 12)+"`n",[System.Text.UTF8Encoding]::new($false))
Write-Output $target
