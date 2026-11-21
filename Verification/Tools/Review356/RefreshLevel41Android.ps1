$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review356\Level41Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL41_PREFLIGHT' -or @($report.path).Count -ne 12 -or $report.bestVacant -ne 0){throw 'Revised Level 41 candidate has not passed'}
foreach($relative in @('M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level41_Egg356.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L041.json') -Force
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review356\Level41DeviceHarness356.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
[IO.File]::WriteAllText((Join-Path $target 'Verification\Review264\Level41DeviceHarness356.cs'),$template,[Text.UTF8Encoding]::new($false))
Write-Output 'Refreshed Level 41 Android candidate and full-board mask'
