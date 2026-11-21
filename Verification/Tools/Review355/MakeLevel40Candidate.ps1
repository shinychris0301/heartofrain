$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\Resources\HOTR_LegacyLevels117\C01_L040.json'
$out=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level40_LaserCrateSoil355.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 40 -or $level.columns -ne 9 -or
   (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant() -ne
       '4f65c81a5a2f6df82a5958b116961c4431105bc4d0bd782f6a5a05aae2073eee'){
    throw 'Unexpected Level 40 baseline'
}
$level.schemaVersion=5
$level.revision='Review355 reference-informed Level 40 laser, crate and soil candidate; not active'
$level.rows=10
$level.movesProposal=18
# Preserve the reference's seven-row crate staircase and two side-mounted
# two-cell locks. The eighth main lane adapts its narrow board to the approved
# nine-column format without shrinking tiles or changing lock footprints.
$level.activeCells=@(
    foreach($y in 0..9){foreach($x in 1..8){[ordered]@{x=$x;y=$y}}}
    foreach($y in @(3,4,6,7)){[ordered]@{x=0;y=$y}}
)
$crates=@(
    foreach($y in 0..6){
        $first=2+$y
        foreach($x in $first..8){[ordered]@{x=$x;y=$y;family='crate';hp=2;color=-1}}
    }
)
$level.obstacles=@(
    $crates
    [ordered]@{x=0;y=3;family='laser';hp=3;color=-1}
    [ordered]@{x=0;y=6;family='laser';hp=3;color=-1}
)
$crateKeys=@{};foreach($c in $crates){$crateKeys["$($c.x),$($c.y)"]=$true}
$level|Add-Member -NotePropertyName coveredFloorCells -NotePropertyValue @(
    $level.activeCells|Where-Object{-not $crateKeys.ContainsKey("$($_.x),$($_.y)")}
) -Force
$level|Add-Member -NotePropertyName soilMode -NotePropertyValue $true -Force
$level|Add-Member -NotePropertyName soilStartsBare -NotePropertyValue $false -Force
$level|Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level.initialPowerUps=@([ordered]@{x=6;y=5;kind=7})
$level.activeColors=@(0,1,2,3)
$occupied=@{};foreach($c in $crates){$occupied["$($c.x),$($c.y)"]=$true}
foreach($y in @(3,4,6,7)){$occupied["0,$y"]=$true}
$occupied['6,5']=$true
$free=@($level.activeCells|Where-Object{-not $occupied.ContainsKey("$($_.x),$($_.y)")})
function HasThree([hashtable]$colors,[int]$x,[int]$y){
    $key="$x,$y";if(-not $colors.ContainsKey($key)){return $false}
    $color=$colors[$key]
    foreach($axis in @(@(1,0),@(0,1))){
        $run=1
        foreach($sign in @(-1,1)){
            for($d=1;$d -le 2;$d++){
                $test="$($x+$axis[0]*$d*$sign),$($y+$axis[1]*$d*$sign)"
                if(-not $colors.ContainsKey($test) -or $colors[$test] -ne $color){break}
                $run++
            }
        }
        if($run -ge 3){return $true}
    }
    return $false
}
$chosen=$null
foreach($attempt in 0..999){
    $random=[Random]::new(355040+$attempt)
    $colors=@{}
    foreach($c in $free){
        $choices=@(0..3|Sort-Object{ $random.Next() })
        foreach($color in $choices){
            $key="$($c.x),$($c.y)";$colors[$key]=$color
            if(-not(HasThree $colors $c.x $c.y)){break}
        }
    }
    $legal=$false
    foreach($c in $free){
        $a="$($c.x),$($c.y)"
        foreach($other in @(@(($c.x+1),$c.y),@($c.x,($c.y+1)))){
            $b="$($other[0]),$($other[1])"
            if(-not $colors.ContainsKey($b) -or $colors[$a] -eq $colors[$b]){continue}
            $old=$colors[$a];$colors[$a]=$colors[$b];$colors[$b]=$old
            if((HasThree $colors $c.x $c.y) -or (HasThree $colors $other[0] $other[1])){$legal=$true}
            $colors[$b]=$colors[$a];$colors[$a]=$old
            if($legal){break}
        }
        if($legal){break}
    }
    if($legal){$chosen=$colors;break}
}
if($null -eq $chosen){throw 'Failed to seed a legal no-match opening'}
$level.initialTiles=@(foreach($c in $free){[ordered]@{x=$c.x;y=$c.y;color=$chosen["$($c.x),$($c.y)"]}})
$level.spawnPoints=@(foreach($x in 1..8){[ordered]@{x=$x;y=9}})
$level.goals=@([ordered]@{family='crate';count=28},[ordered]@{family='laser';count=2},[ordered]@{family='floor';count=28})
$level.familiesPresent=@('crate','laser')
$level.introducedFamilies=@()
$level.targetTypeCount=3
$level.targetTypeLimit=3
$level.tileSeed=355040
$level.obstaclePlacement='Two side-mounted two-cell Laser Locks and a 28-crate staircase at the lower right.'
$level.cellOccupancy='Nine columns; eight main gem lanes and a side lock lane. Soil starts under the 28 crates.'
$level.difficultyIntent='Reference-informed opening; scripted and human difficulty remain to be checked.'
$level.validation='Candidate only. Native opening shows 74 cells, 18 moves, 28 crates, two locks, 28 soil and one multicolor power. This is a nine-column adaptation.'
$level.metrics=[ordered]@{activeCells=84;occupiedObstacleCells=32;logicalObstacles=30;coveragePercent=38.1;targetTypes=3;damageUnits=62;goalUnits=58}
[IO.File]::WriteAllText($out,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $out SHA256=$((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant())"
