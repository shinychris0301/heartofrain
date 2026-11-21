$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review413';$work='E:\HOTR_BuildTemp\Review413\Native'
New-Item -ItemType Directory -Force -Path $out,$work,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW413_OUTPUT=$out
$args413='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.GrassBed413Verification.Run -logFile "'+(Join-Path $out 'NativeGPUChecks.log')+'"'
$p=Start-Process 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args413 -PassThru -Wait -WindowStyle Hidden
if($p.ExitCode -ne 0){throw 'Native grass-bed GPU check failed'}
$r=Get-Content (Join-Path $out 'NativeGPUChecks.json') -Raw|ConvertFrom-Json;if($r.status -ne 'PASS_GRASS413_GPU'){throw $r.error};$r|Select-Object status,assertions,joinPixels,shapes,leafFall