$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$output = Join-Path $root 'Verification\Evidence\Review367\Level50AssistedPreflight.json'
$log = Join-Path $root 'Verification\Evidence\Review367\Level50AssistedPreflight.log'
$temp = 'E:\HOTR_BuildTemp\Review367\UnityTemp'
New-Item -ItemType Directory -Path (Split-Path $output),$temp -Force | Out-Null
$env:TEMP=$temp;$env:TMP=$temp;$env:HOTR_REVIEW367_OUTPUT=$output
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments = '-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level50EggSafeFloorAssisted367Verification.Run -logFile "'+$log+'"'
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if (-not (Test-Path -LiteralPath $output)) { throw "Level 50 preflight report missing; Unity exit $($process.ExitCode)" }
$result=Get-Content -LiteralPath $output -Raw|ConvertFrom-Json
if ($process.ExitCode -ne 0 -or $result.status -ne 'PASS_LEVEL50_PREFLIGHT') { throw "Level 50 preflight failed: $($result.error)" }
Write-Output "$($result.status) actions=$($result.bestActions) movesLeft=$($result.bestMoves)"
