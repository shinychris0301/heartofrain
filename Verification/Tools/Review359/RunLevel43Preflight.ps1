$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$out = Join-Path $root 'Verification\Evidence\Review359\Level43Preflight.json'
$log = Join-Path $root 'Verification\Evidence\Review359\Level43Preflight.log'
$temp = 'E:\HOTR_BuildTemp\Review359\Temp'
New-Item -ItemType Directory -Path (Split-Path $out), $temp -Force | Out-Null
$env:TEMP = $temp
$env:TMP = $temp
$env:HOTR_REVIEW359_OUTPUT = $out
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments = '-batchmode -nographics -quit -projectPath "' + (Join-Path $root 'Unity') + '" -executeMethod HeartOfTheRain.Verification.Level43EggViolet359Verification.Run -logFile "' + $log + '"'
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $out)) { throw "Level 43 candidate failed; see $out and $log" }
$report = Get-Content -LiteralPath $out -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS_LEVEL43_PREFLIGHT') { throw "$($report.status): $($report.error)" }
Write-Output "$($report.status) actions=$($report.bestActions) moves=$($report.bestMoves) openingLegal=$($report.openingLegal)"
