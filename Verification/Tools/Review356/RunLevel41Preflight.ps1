$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review356'
$temp='E:\HOTR_BuildTemp\Review356\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW356_OUTPUT=Join-Path $evidence 'Level41Preflight.json'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$log=Join-Path $evidence 'Level41Preflight.log'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level41Egg356Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $env:HOTR_REVIEW356_OUTPUT)){throw "Level 41 preflight failed: $($process.ExitCode); see $log"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW356_OUTPUT -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_LEVEL41_PREFLIGHT'){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) firstEggs=$($result.firstEggs) bestEggs=$($result.bestEggs) bestStatus=$($result.bestStatus)"
