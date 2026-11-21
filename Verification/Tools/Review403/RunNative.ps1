$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review403'
$work='E:\HOTR_BuildTemp\Review403\Native'
New-Item -ItemType Directory -Force -Path $out,$work,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:HOTR_REVIEW403_NATIVE_OUTPUT=Join-Path $out 'NativeChecks.json'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.LevelOneObstacle403Verification.Run -logFile "'+(Join-Path $out 'NativeChecks.log')+'"'
$process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if($process.ExitCode -ne 0){throw 'Native Level 1 check failed; see NativeChecks.json/log'}
$report=Get-Content -LiteralPath $env:HOTR_REVIEW403_NATIVE_OUTPUT -Raw|ConvertFrom-Json
$report | Select-Object status,@{n='checks';e={$_.checks.Count}},routeActions,routeMovesLeft,error
