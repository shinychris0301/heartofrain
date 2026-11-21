$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review442'
$work='E:\HOTR_BuildTemp\Review442\Native'
New-Item -ItemType Directory -Force -Path $out,$work,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW442_NATIVE_OUTPUT=$out
$args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.LevelThirtyGuardian442Verification.Run -logFile "'+(Join-Path $out 'NativeChecks.log')+'"'
$started=Get-Date
$p=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
if(!(Test-Path -LiteralPath (Join-Path $out 'NativeChecks.json')) -or (Get-Item -LiteralPath (Join-Path $out 'NativeChecks.json')).LastWriteTime -lt $started){throw 'Native run produced no fresh report; inspect NativeChecks.log'}
$r=Get-Content -LiteralPath (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json
$r|Select-Object status,checks,routeActions,routeMovesLeft,error
if($p.ExitCode -ne 0){exit $p.ExitCode}
