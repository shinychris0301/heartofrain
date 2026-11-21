$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review404'
$work='E:\HOTR_BuildTemp\Review404\Native'
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:HOTR_REVIEW404_GRAVITY_OUTPUT=Join-Path $out 'GravityDiagnostic.json'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.LevelTwoGravity404Diagnostic.Run -logFile "'+(Join-Path $out 'GravityDiagnostic.log')+'"'
$process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if($process.ExitCode -ne 0){throw 'Native diagnostic failed; see log'}
$report=Get-Content -LiteralPath $env:HOTR_REVIEW404_GRAVITY_OUTPUT -Raw|ConvertFrom-Json
$report.samples|Select-Object mode,accepted,moves,crates,powers,error
