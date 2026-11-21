$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review354\Integrated'
$env:HOTR_REVIEW98_OUT=$evidence
$env:TEMP='E:\HOTR_BuildTemp\Review354\Temp';$env:TMP=$env:TEMP
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$log=Join-Path $evidence 'ObstacleIntroduction.log'
$args='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.ObstacleIntroduction98Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
$report=Join-Path $evidence 'ObstacleIntroduction98.json'
if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $report)){throw "Introduction check failed; see $log"}
$result=Get-Content -LiteralPath $report -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_NATIVE_OBSTACLE_INTRODUCTION98_RULES'){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) checks=$($result.checks)"
