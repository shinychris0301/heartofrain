param(
    [string]$Project = 'E:\Projects\Heart_of_the_Rain',
    [string]$Output = 'E:\Projects\Heart_of_the_Rain\Verification\Evidence\Review281\SpriteCellBounds.json'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$asset = Get-Content -LiteralPath (Join-Path $Project 'Unity\Assets\HeartOfTheRain\M48\M48Chapter01Boards.asset') -Raw
$names = @('Lantern', 'Leaf', 'Heart', 'Amethyst', 'Sun', 'WaterDrop')
$results = @()
for ($i = 0; $i -lt $names.Length; $i++) {
    $pattern = "(?ms)^  - key: tile$i\r?\n    texture:.*?\r?\n    canvasCells: ([0-9.]+)\r?\n    resource: HOTR_GameplayR2/Tiles/Tile_$($names[$i])\r?\n    pivotX: ([0-9.]+)\r?\n    pivotY: ([0-9.]+)"
    $match = [regex]::Match($asset, $pattern)
    if (-not $match.Success) { throw "Tile binding missing: $($names[$i])" }
    $scale = [double]::Parse($match.Groups[1].Value, [cultureinfo]::InvariantCulture)
    $pivotX = [double]::Parse($match.Groups[2].Value, [cultureinfo]::InvariantCulture)
    $pivotY = [double]::Parse($match.Groups[3].Value, [cultureinfo]::InvariantCulture)
    $path = Join-Path $Project "Unity\Assets\HeartOfTheRain\Gameplay\Art\RevisionR2\Resources\HOTR_GameplayR2\Tiles\Tile_$($names[$i]).png"
    $bitmap = [System.Drawing.Bitmap]::FromFile($path)
    try {
        $minX = $bitmap.Width; $minY = $bitmap.Height; $maxX = -1; $maxY = -1
        for ($y = 0; $y -lt $bitmap.Height; $y++) {
            for ($x = 0; $x -lt $bitmap.Width; $x++) {
                if ($bitmap.GetPixel($x, $y).A -lt 128) { continue }
                if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
                if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
            }
        }
        if ($maxX -lt 0) { throw "Tile has no visible pixels: $($names[$i])" }
        $left = ($minX / $bitmap.Width - $pivotX) * $scale
        $right = (($maxX + 1) / $bitmap.Width - $pivotX) * $scale
        $bottom = ((1 - ($maxY + 1) / $bitmap.Height) - $pivotY) * $scale
        $top = ((1 - $minY / $bitmap.Height) - $pivotY) * $scale
        $width = $right - $left; $height = $top - $bottom
        $inside = $left -ge -0.5 -and $right -le 0.5 -and $bottom -ge -0.5 -and $top -le 0.5
        if (-not $inside -or [math]::Max($width, $height) -lt 0.96) {
            throw "Visible pixels do not fill and stay within one cell: $($names[$i])"
        }
        $results += [ordered]@{ tile = $names[$i]; left = [math]::Round($left, 4); right = [math]::Round($right, 4); bottom = [math]::Round($bottom, 4); top = [math]::Round($top, 4); maxOccupancy = [math]::Round([math]::Max($width, $height), 4) }
    } finally { $bitmap.Dispose() }
}
$report = [ordered]@{ status = 'PASS_SPRITE_CELL_BOUNDS'; scope = 'Alpha >= 128 source pixels for six imported R2 tile PNGs, checked against active board bindings. Rendered Android capture is separate.'; tiles = $results }
New-Item -ItemType Directory -Path (Split-Path $Output) -Force | Out-Null
[System.IO.File]::WriteAllText($Output, ($report | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))
Write-Output $report.status
