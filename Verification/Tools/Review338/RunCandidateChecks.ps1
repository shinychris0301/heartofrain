$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review338'
$temp='E:\HOTR_BuildTemp\Review338\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW338_OUTPUT=Join-Path $evidence 'Level27Candidate.json'
$log=Join-Path $evidence 'Level27Candidate.log'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level27SpiritViolet338Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if(-not (Test-Path -LiteralPath $env:HOTR_REVIEW338_OUTPUT)){throw "Unity did not report; exit $($process.ExitCode)"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW338_OUTPUT -Raw|ConvertFrom-Json
Write-Output "$($result.status): $($result.error)"
if($process.ExitCode -ne 0 -or $result.status -ne 'PASS_LEVEL27_CANDIDATE'){exit 1}
