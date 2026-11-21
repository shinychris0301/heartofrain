$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review419'
$work='E:\HOTR_BuildTemp\Review419\Native'
New-Item -ItemType Directory -Force -Path $out,$work,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:HOTR_REVIEW419_NATIVE_OUTPUT=$out
$arguments='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.LevelThirteenSleeves419Verification.Run -logFile "'+(Join-Path $out 'NativeChecks.log')+'"'
$process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if($process.ExitCode -ne 0){throw 'Native Level 13 check failed; see NativeChecks.json/log'}
$report=Get-Content -LiteralPath (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json
$report | Select-Object status,@{n='checks';e={$_.checks.Count}},routeActions,routeMovesLeft,error
