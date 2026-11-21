$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$output=Join-Path $root 'Verification\Evidence\GoldenHeart\Review400'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$levelRoot=Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels'
$board=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\M48\M48Chapter01Boards.asset'))
$block=[regex]::Match($board,'(?ms)^  levels:\r?\n(.*?)(?=^  [A-Za-z]|\z)')
$bound=@([regex]::Matches($block.Groups[1].Value,'guid: ([a-f0-9]{32})')|ForEach-Object {$_.Groups[1].Value})
if($bound.Count -ne 50){throw 'Expected fifty actual M48 level bindings'}
$reference=Import-Csv -LiteralPath (Join-Path $root 'Verification\Evidence\MatchVillains237\Levels.csv')
$late=Get-Content -LiteralPath (Join-Path $output 'LateReferenceOpenings.json') -Raw -Encoding UTF8|ConvertFrom-Json
$rows=@(foreach($number in 1..50){
 $path=Join-Path $levelRoot ('C01_L{0:D3}.json' -f $number)
 $level=Get-Content -LiteralPath $path -Raw -Encoding UTF8|ConvertFrom-Json
 $guid=[regex]::Match([IO.File]::ReadAllText($path+'.meta'),'(?m)^guid: ([a-f0-9]{32})').Groups[1].Value
 if($level.globalLevel -ne $number -or $bound[$number-1] -ne $guid){throw ('Actual campaign binding differs at level '+$number)}
 $ref=@($reference|Where-Object {[string]$_.level -eq [string]$number})|Select-Object -Last 1
 $nativeRelative=('Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L{0:D3}.json' -f $number)
 $nativePath=Join-Path $root $nativeRelative
 $native=if(Test-Path -LiteralPath $nativePath){Get-Content -LiteralPath $nativePath -Raw -Encoding UTF8|ConvertFrom-Json}else{$null}
 $lateRow=$late.levels|Where-Object level -eq $number|Select-Object -First 1
 $selectedReference=if($native -and $native.opening.moves){
  [pscustomobject]@{source=$nativeRelative;sourceSha256=(Get-FileHash -LiteralPath $nativePath).Hash.ToLowerInvariant();scope='Identified native version 7315 study; retain record qualifications';moves=$native.opening.moves;columns=$native.opening.columns;rows=$native.opening.rows;activeCells=$native.opening.active_cells;goals=$native.opening.goals;openingPowers=$native.opening.opening_powers;tutorial=$ref.tutorial;qualifications=$native.qualifications}
 }elseif($lateRow){$lateRow}else{[pscustomobject]@{source='Verification/Evidence/MatchVillains237/Levels.csv';scope='Older Windows consumer-catalog study; app version unverified';moves=$ref.moves_initial;goals=$ref.goals;board=$ref.dimensions_and_mask;tutorial=$ref.tutorial}}
 $obstacles=@($level.obstacles|Where-Object {$_ -ne $null}|Group-Object family|ForEach-Object{
  $hp=@($_.Group|ForEach-Object {[int]$_.hp})
  [pscustomobject]@{family=$_.Name;owners=$_.Count;hitPoints=($hp|Sort-Object -Unique)}
 })
 $powers=@($level.initialPowerUps|Where-Object {$_ -ne $null})
 [pscustomobject]@{
  level=$number;source=('Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{0:D3}.json' -f $number)
  sourceSha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant();guid=$guid
  columns=$level.columns;rows=$level.rows;activeCells=@($level.activeCells).Count;moves=$level.movesProposal
  colors=@($level.activeColors);goals=@($level.goals);obstacles=$obstacles
  openingPowers=$powers;openingPowerCount=$powers.Count
  freeOpeningRam=($level.freeOpeningRam -eq $true);freeOpeningAxe=($level.freeOpeningAxe -eq $true)
  coveredFloorCells=@($level.coveredFloorCells|Where-Object {$_ -ne $null}).Count
  soilMode=($level.soilMode -eq $true);soilStartsBare=($level.soilStartsBare -eq $true)
  cabinetHitLimitPerTurn=$level.cabinetHitLimitPerTurn;ghostReleaseLimitPerTurn=$level.ghostReleaseLimitPerTurn
  standaloneIntroTitle=$level.introductionTitle;standaloneIntroInstruction=$level.introductionInstruction
  reference=$selectedReference
  earlierWindowsObservation=if($ref){[pscustomobject]@{moves=$ref.moves_initial;goals=$ref.goals;board=$ref.dimensions_and_mask;tutorial=$ref.tutorial;aids=$ref.aids;unknowns=$ref.unknowns;openingCapture=$ref.opening_capture}}else{$null}
 }
})
[pscustomobject]@{scope='Actual M48-bound local campaign definitions and retained reference CSV; source inventory only, not rendered or player verification';levels=$rows}|ConvertTo-Json -Depth 14|Set-Content -LiteralPath (Join-Path $output 'CampaignInventory.json') -Encoding UTF8
$rows|ForEach-Object{[pscustomobject]@{Level=$_.level;Board=([string]$_.columns+'x'+$_.rows);Cells=$_.activeCells;Moves=$_.moves;Goals=(($_.goals|ForEach-Object {$_.family+':'+$_.count})-join ', ');OpeningPowers=$_.openingPowerCount;ReferenceMoves=$_.reference.moves;FreeRam=$_.freeOpeningRam;FreeAxe=$_.freeOpeningAxe;Sha256=$_.sourceSha256}}|Export-Csv -LiteralPath (Join-Path $output 'CampaignInventory.csv') -NoTypeInformation -Encoding UTF8
'Inventory: '+$rows.Count+' verified active level bindings.'
