$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain'
foreach($relative in @('M46\Runtime\M46AtlasBank.cs','M47\Runtime\GameplayCommandPreparation.cs',
    'M48\Runtime\AdvancedObstaclePresentationPure.cs','M48\M48Chapter01Boards.asset')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
$relative='Gameplay\Art\Review354';$destination=Join-Path $target $relative
if(Test-Path -LiteralPath $destination){throw 'Steel art already copied to isolated build; use a fresh revision for another edit'}
Copy-Item -LiteralPath (Join-Path $source $relative) -Destination $destination -Recurse
Copy-Item -LiteralPath (Join-Path $source ($relative+'.meta')) -Destination ($destination+'.meta')
Write-Output 'Prepared Level 39 steel casing art in E: isolated Android clone'
