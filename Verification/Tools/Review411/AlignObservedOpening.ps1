$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review411';$path=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L006.json';$utf8=[Text.UTF8Encoding]::new($false)
$rows=@('RYBRBRBBY','YGRGYBGRG','BGYBYGYRY','GYGGBRRGR')
# Top row y=9 to y=6. Four project tile identities map to the observed colors.
$colors=@{G=1;R=2;Y=4;B=5};$raw=[IO.File]::ReadAllText($path);$changes=[Collections.Generic.List[object]]::new();$seen=[Collections.Generic.HashSet[string]]::new()
$pattern='("x":\s*)(\d+),(\s*"y":\s*)(\d+),(\s*"color":\s*)(\d+)'
$replaced=[regex]::Replace($raw,$pattern,[Text.RegularExpressions.MatchEvaluator]{param($m)
 $x=[int]$m.Groups[2].Value;$y=[int]$m.Groups[4].Value;if($x -gt 8 -or $y -lt 6 -or $y -gt 9){throw 'Unexpected opening tile coordinate'};$key=$x.ToString()+','+$y;if(!$seen.Add($key)){throw 'Duplicate opening tile'};$color=$colors[[string]$rows[9-$y][$x]];if($null -eq $color){throw 'Unmapped opening color'};$old=[int]$m.Groups[6].Value;if($old -ne $color){$changes.Add([pscustomobject]@{x=$x;y=$y;before=$old;after=$color})};return $m.Groups[1].Value+$x+','+$m.Groups[3].Value+$y+','+$m.Groups[5].Value+$color
})
if($seen.Count -ne 36){throw 'Expected exactly 36 visible upper-row tiles'}
[IO.File]::WriteAllText($path,$replaced,$utf8)
$reference=Get-Content (Join-Path $out 'Reference\Index.json') -Raw|ConvertFrom-Json
[pscustomobject]@{scope='Manual visual transcription of the 36 visible opening colors from the retained native reference screenshot. New project artwork retained; no hidden refill data imported.';referenceImage='Reference/Opening.png';referenceSha256=($reference.assets|Where-Object name -eq 'Opening.png').sha256;rowsTopToBottom=$rows;projectColorMapping=$colors;changedTiles=$changes.ToArray()}|ConvertTo-Json -Depth 7|Set-Content -LiteralPath (Join-Path $out 'ObservedOpeningColors.json') -Encoding UTF8
'Aligned '+$changes.Count+' of 36 opening colors to the observed reference.'
