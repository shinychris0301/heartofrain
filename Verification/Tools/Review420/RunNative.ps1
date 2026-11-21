param([string]$ReportName='Isolation',[switch]$GPU)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review420'
$work='E:\HOTR_BuildTemp\Review420'
New-Item -ItemType Directory -Force -Path $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW420_OUTPUT=$out;$env:HOTR_REVIEW420_GPU=if($GPU){'1'}else{'0'}
$graphics=if($GPU){''}else{' -nographics'}
$args='-batchmode'+$graphics+' -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.CasingIsolation420Verification.Run -logFile "'+(Join-Path $out ($ReportName+'.log'))+'"'
$process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
$report=Get-Content -LiteralPath (Join-Path $out 'Isolation.json') -Raw|ConvertFrom-Json
if($ReportName -ne 'Isolation'){Copy-Item -LiteralPath (Join-Path $out 'Isolation.json') -Destination (Join-Path $out ($ReportName+'.json')) -Force}
$report | Select-Object status,checks,error
if($process.ExitCode -ne 0){exit $process.ExitCode}
