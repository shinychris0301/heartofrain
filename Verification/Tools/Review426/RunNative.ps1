$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review426';$work='E:\HOTR_BuildTemp\Review426'
New-Item -ItemType Directory -Force $out,(Join-Path $work 'Temp'),(Join-Path $work 'GiCache')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW426_NATIVE_OUTPUT=$out
$args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.TutorialCoverage426Verification.Run -logFile "'+(Join-Path $out 'Native.log')+'"'
$p=Start-Process 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode -ne 0){throw 'Native tutorial baseline failed; see Native.log'}
$j=Get-Content (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json;$j|Select-Object status,checks,engineErrors,error