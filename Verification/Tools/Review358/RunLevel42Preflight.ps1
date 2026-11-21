$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$out = Join-Path $root 'Verification\Evidence\Review358\Level42Preflight.json'
$log = Join-Path $root 'Verification\Evidence\Review358\Level42Preflight.log'
$temp = 'E:\HOTR_BuildTemp\Review358\Temp'
New-Item -ItemType Directory -Path (Split-Path $out), $temp -Force | Out-Null
$env:TEMP = $temp
$env:TMP = $temp
$env:HOTR_REVIEW358_OUTPUT = $out
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments = '-batchmode -nographics -quit -projectPath "' + (Join-Path $root 'Unity') + '" -executeMethod HeartOfTheRain.Verification.Level42EggCrate358Verification.Run -logFile "' + $log + '"'
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $out)) { throw "Level 42 candidate failed; see $out and $log" }
$report = Get-Content -LiteralPath $out -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL42_PREFLIGHT') { throw "$($report.status): $($report.error)" }
Write-Output "$($report.status) actions=$($report.bestActions) moves=$($report.bestMoves) first=$($report.firstEggs)/$($report.firstCrates)"
