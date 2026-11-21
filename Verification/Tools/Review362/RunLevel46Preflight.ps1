$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$output = Join-Path $root 'Verification\Evidence\Review362\Level46Preflight.json'
$log = Join-Path $root 'Verification\Evidence\Review362\Level46Preflight.log'
$temp = 'E:\HOTR_BuildTemp\Review362\UnityTemp'
New-Item -ItemType Directory -Path (Split-Path $output),$temp -Force | Out-Null
$env:TEMP=$temp;$env:TMP=$temp;$env:HOTR_REVIEW362_OUTPUT=$output
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments = '-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level46EmeraldCabinet362Verification.Run -logFile "'+$log+'"'
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if (-not (Test-Path -LiteralPath $output)) { throw "Level 46 preflight report missing; Unity exit $($process.ExitCode)" }
$result=Get-Content -LiteralPath $output -Raw|ConvertFrom-Json
if ($process.ExitCode -ne 0 -or $result.status -ne 'PASS_LEVEL46_PREFLIGHT') { throw "Level 46 preflight failed: $($result.error)" }
Write-Output "$($result.status) actions=$($result.bestActions) movesLeft=$($result.bestMoves)"
