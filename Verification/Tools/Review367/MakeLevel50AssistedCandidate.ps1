$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level50_EggSafeFloor366.json'
$target=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level50_EggSafeFloorAssisted367.json'
$level=Get-Content -LiteralPath $source -Raw|ConvertFrom-Json
if($level.globalLevel -ne 50 -or $level.columns -ne 9 -or $level.rows -ne 11){throw 'Unexpected Level 50 baseline candidate'}
$level.revision='Review367 assisted reference-informed Level 50 candidate; not active'
$level.initialPowerUps=@(
    [ordered]@{x=0;y=10;kind=7},[ordered]@{x=1;y=10;kind=21},
    [ordered]@{x=2;y=10;kind=11},[ordered]@{x=0;y=9;kind=16}
)
$taken=@{};foreach($p in $level.initialPowerUps){$taken["$($p.x),$($p.y)"]=$true}
$level.initialTiles=@($level.initialTiles|Where-Object {-not $taken.ContainsKey("$($_.x),$($_.y)")})
if(@($level.initialTiles).Count -ne 8){throw 'Four opening powers must replace four gems'}
$level.difficultyIntent='Local four-power opening assistance to make the chapter finale playable; reference opening has no starters.'
$level.validation='Inactive assisted candidate. Retains the reference 22 moves, 55 eggs, 12 coins, four bulbs, 79 floor targets and stair-step geometry; four authored opening powers are a deliberate local balance deviation.'
$level.balancePass=[ordered]@{status='DRAFT_NOT_VALIDATED';scope='Model and device route pending; powered opening differs from native reference'}
$level.metrics=[ordered]@{activeCells=83;occupiedObstacleCells=71;openingPowerCells=4;coveragePercent=85.54;targetTypes=4;goalUnits=150}
[IO.File]::WriteAllText($target,($level|ConvertTo-Json -Depth 50)+"`n",[Text.UTF8Encoding]::new($false))
Write-Output "Created $target SHA256=$((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant())"
