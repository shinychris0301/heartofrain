$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source = Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L026.json'
$target = Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates\Level26_RocketEmerald337.json'
$level = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
function SetField([string]$name, $value) { $level | Add-Member -NotePropertyName $name -NotePropertyValue $value -Force }
$active = @(for ($y = 0; $y -lt 11; $y++) { for ($x = 0; $x -lt 9; $x++) { [ordered]@{ x = $x; y = $y } } })
$crates = @(
    foreach ($y in @(0, 10)) { foreach ($x in @(1, 2, 3, 5, 6, 7)) { [ordered]@{ x = $x; y = $y; family = 'crate'; hp = 2 } } }
    foreach ($y in 1..9) { foreach ($x in @(0, 4, 8)) { [ordered]@{ x = $x; y = $y; family = 'crate'; hp = 1 } } }
)
$emeralds = @(
    foreach ($x in @(1, 3, 5, 7)) { [ordered]@{ x = $x; y = 1; family = 'emerald'; hp = 9 } }
    foreach ($x in @(2, 6)) { [ordered]@{ x = $x; y = 2; family = 'emerald'; hp = 8 } }
)
$powers = @(
    [ordered]@{ x = 0; y = 10; kind = 4 }, [ordered]@{ x = 4; y = 10; kind = 5 }, [ordered]@{ x = 8; y = 10; kind = 4 },
    [ordered]@{ x = 0; y = 0; kind = 5 }, [ordered]@{ x = 4; y = 0; kind = 4 }, [ordered]@{ x = 8; y = 0; kind = 5 }
)
$floor = @([ordered]@{ x = 2; y = 1 }, [ordered]@{ x = 6; y = 1 })
$occupied = @{}
foreach ($o in $crates + $powers) { $key = "$($o.x),$($o.y)"; if ($occupied.ContainsKey($key)) { throw "Overlap at $key" }; $occupied[$key] = $true }
foreach ($o in $emeralds) { foreach ($y in $o.y..($o.y + $o.hp - 1)) { $key = "$($o.x),$y"; if ($occupied.ContainsKey($key)) { throw "Overlap at $key" }; $occupied[$key] = $true } }
foreach ($p in $floor) { $key = "$($p.x),$($p.y)"; if ($occupied.ContainsKey($key)) { throw "Covered floor overlaps $key" } }
if ($active.Count -ne 99 -or $crates.Count -ne 39 -or $emeralds.Count -ne 6 -or $powers.Count -ne 6 -or $occupied.Count -ne 97) { throw 'Level 26 opening inventory differs' }
SetField 'schemaVersion' 5
SetField 'revision' 'Review337 reference-informed Level 26 candidate; not active'
SetField 'columns' 9
SetField 'rows' 11
SetField 'activeCells' $active
SetField 'initialTiles' @()
SetField 'initialPowerUps' $powers
SetField 'obstacles' @($crates + $emeralds)
SetField 'coveredFloorCells' $floor
SetField 'activeColors' @(1, 2, 4, 5)
SetField 'tileSeed' 58226
SetField 'spawnPoints' @(0..8 | ForEach-Object { [ordered]@{ x = $_; y = 10 } })
SetField 'deliveryExits' @()
SetField 'movesProposal' 21
SetField 'goals' @([ordered]@{ family = 'crate'; count = 39 }, [ordered]@{ family = 'emerald'; count = 6 }, [ordered]@{ family = 'floor'; count = 97 })
SetField 'familiesPresent' @('crate', 'emerald')
SetField 'introducedFamilies' @()
SetField 'introduces' $null
SetField 'targetTypeCount' 3
SetField 'difficultyIntent' 'Six opening Rockets release emerald lanes and a dense crate frame'
SetField 'lesson' 'Activate the opening Rockets, then clear the crates and retract all six emerald pillars.'
SetField 'metrics' ([ordered]@{ status = 'REFERENCE_ADAPTED_CANDIDATE'; activeCells = 99; occupiedObstacleCells = 91; coveragePercent = 91.92; coverageCapPercent = 92.0 })
SetField 'integrationNotes' @(
    'The native Level 26 shows a full 9x11 opening with 21 moves, 39 Crates, six Emeralds, 97 unpainted floor cells and six Rockets without player starter selection.',
    'The two purple floor cells and shorter inner Emerald anchors are visible; exact pillar damage and initial Crate hit points are not observed. Top and bottom Crates use two hits as a local stage choice.',
    'No reward, stock item or paid aid is consumed by the authored Rockets. A deterministic solver clear is a functional check, not a human difficulty rating.'
)
SetField 'balancePass' ([ordered]@{ status = 'REVIEW337_NOT_HUMAN_VALIDATED'; scope = 'Native reference opening and one assisted clear; no exact hidden-rule claim.' })
SetField 'validation' ([ordered]@{ status = 'REVIEW337_NOT_VALIDATED' })
SetField 'mossRegrowth' ([ordered]@{ enabled = $false; interval = 2; limit = 0 })
SetField 'refillBelowFixedObstacles' $true
SetField 'anchoredCrates' $true
SetField 'cabinetHitLimitPerTurn' 0
SetField 'freeOpeningRam' $false
SetField 'freeOpeningAxe' $false
[IO.File]::WriteAllText($target, (ConvertTo-Json -InputObject $level -Depth 30) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output $target
