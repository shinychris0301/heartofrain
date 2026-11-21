$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L021.json'
$destination=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level21_LanternCabinets330.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
$rows=@(
    'RRGYYRGYR',
    'YG##R##GY',
    'GY##R##GG',
    'GBGRYGBRB',
    'BYGBYRYRG',
    'RRBYGBRYG',
    'YG##R##YB',
    'YG##R##GR',
    'RRYRYRGRY'
)
$colors=@{R=2;G=1;Y=4;B=5}
$tiles=@()
for($row=0;$row -lt $rows.Count;$row++){
    if($rows[$row].Length -ne 9){throw "Bad row $row"}
    for($col=0;$col -lt 9;$col++){
        $symbol=[string]$rows[$row][$col]
        if($symbol -eq '#'){continue}
        if(-not $colors.ContainsKey($symbol)){throw "Unknown tile $symbol"}
        $tiles+=@{x=$col;y=8-$row;color=$colors[$symbol]}
    }
}
if($tiles.Count -ne 65){throw "Expected 65 visible tiles; got $($tiles.Count)"}
$level.revision='Review330 isolated Level 21 four-lantern-cabinet candidate'
$level.rows=9;$level.columns=9;$level.movesProposal=27;$level.tileSeed=58221
$level.activeCells=@(foreach($y in 0..8){foreach($x in 0..8){@{x=$x;y=$y}}})
$level.initialTiles=$tiles
$level.obstacles=@(
    @{x=2;y=6;family='cabinet';hp=5},@{x=5;y=6;family='cabinet';hp=5},
    @{x=2;y=1;family='cabinet';hp=5},@{x=5;y=1;family='cabinet';hp=5}
)
$level.activeColors=@(1,2,4,5)
$level.spawnPoints=@(foreach($x in 0..8){@{x=$x;y=8}})
$level.goals=@(@{family='rainlight';count=16})
$level.mossRegrowth=$null
$level | Add-Member -NotePropertyName refillBelowFixedObstacles -NotePropertyValue $true -Force
$level | Add-Member -NotePropertyName cabinetHitLimitPerTurn -NotePropertyValue 2 -Force
$level.introduces='cabinet';$level.introducedFamilies=@('cabinet');$level.familiesPresent=@('cabinet')
$level.introductionTitle='Lantern cabinets'
$level.introductionInstruction='Match beside a cabinet to open it, then collect the four lantern lights inside.'
$level.lesson=$level.introductionInstruction
$level.difficultyIntent='Introduction'
$level.metrics.status='REVIEW330_MODEL_CHECK_PENDING';$level.metrics.activeCells=81;$level.metrics.occupiedObstacleCells=16;$level.metrics.coveragePercent=19.75
$level.validation.status='REVIEW330_NOT_VALIDATED'
$level.balancePass.status='REVIEW330_NOT_VALIDATED'
$level.balancePass.scope='Observed 9x8/27/16 reference adapted to approved nine-row minimum; no human balance claim.'
$json=$level|ConvertTo-Json -Depth 16
[IO.File]::WriteAllText($destination,$json+"`n",[Text.UTF8Encoding]::new($false))
if(-not (Test-Path -LiteralPath ($destination+'.meta'))){
    [IO.File]::WriteAllText($destination+'.meta',"fileFormatVersion: 2`nguid: 84ca30e3627e4f4497052e3c9f1e0330`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n",[Text.UTF8Encoding]::new($false))
}
Write-Output "Level 21 review-only candidate: $destination"
