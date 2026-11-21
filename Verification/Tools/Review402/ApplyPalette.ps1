$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$proposal=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402\PaletteProposal.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($proposal.status -ne 'PASS_PALETTE402_PROPOSAL' -or $proposal.levels -ne 50){throw 'Native Unity proposal must pass first'}
$utf8=[Text.UTF8Encoding]::new($false)
foreach($row in $proposal.proposals){
 $name='C01_L{0:D3}.json' -f [int]$row.level
 $path=Join-Path $root ('Unity\Assets\HeartOfTheRain\M47\Data\Levels\'+$name)
 $archive=Join-Path $root ('Unity\Assets\HeartOfTheRain\Resources\HOTR_LegacyLevels402\'+$name)
 if((Get-FileHash -LiteralPath $archive).Hash.ToLowerInvariant() -ne $row.sourceHash){throw ('Archived source mismatch '+$name)}
 if((Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $row.sourceHash){throw ('Current source changed since proposal '+$name)}
 $level=Get-Content -LiteralPath $path -Raw -Encoding UTF8|ConvertFrom-Json
 if($level.initialTiles.Count -ne $row.tiles.Count){throw 'Tile geometry changed'}
 for($i=0;$i -lt $level.initialTiles.Count;$i++){
  if($level.initialTiles[$i].x -ne $row.tiles[$i].x -or $level.initialTiles[$i].y -ne $row.tiles[$i].y){throw 'Tile position changed'}
  $level.initialTiles[$i].color=[int]$row.tiles[$i].color
 }
 $level.activeColors=@($row.palette|ForEach-Object {[int]$_})
 $level|Add-Member -NotePropertyName tilePaletteVersion -NotePropertyValue 1 -Force
 [IO.File]::WriteAllText($path,($level|ConvertTo-Json -Depth 25),$utf8)
}
'Applied four-tile palette to all 50 levels; masks, obstacles, budgets, targets and asset GUIDs preserved.'
