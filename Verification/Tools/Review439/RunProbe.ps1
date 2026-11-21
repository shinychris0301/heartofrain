$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$work='E:\HOTR_BuildTemp\Review439';$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review439';$env:HOTR_REVIEW439_PROBE=Join-Path $out 'SeedProbe.json'
$arguments='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.Level27Probe439Verification.Run -logFile "'+(Join-Path $out 'SeedProbe.log')+'"'
New-Item -ItemType Directory -Force -Path $env:TEMP,$out|Out-Null
$began=Get-Date
$process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $env:HOTR_REVIEW439_PROBE) -or (Get-Item -LiteralPath $env:HOTR_REVIEW439_PROBE).LastWriteTime -lt $began){throw 'Seed probe failed or produced no fresh report'}
$report=Get-Content -LiteralPath $env:HOTR_REVIEW439_PROBE -Raw|ConvertFrom-Json;if($report.status -ne 'PASS_LEVEL27_PROBE439' -or $report.error){throw 'Seed probe report failed'};Get-Content -LiteralPath $env:HOTR_REVIEW439_PROBE
