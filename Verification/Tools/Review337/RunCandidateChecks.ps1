$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review337'
$temp='E:\HOTR_BuildTemp\Review337\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW337_OUTPUT=Join-Path $evidence 'Level26Candidate.json'
$log=Join-Path $evidence 'Level26Candidate.log'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level26RocketEmerald337Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if(-not (Test-Path -LiteralPath $env:HOTR_REVIEW337_OUTPUT)){throw "Unity did not report; exit $($process.ExitCode)"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW337_OUTPUT -Raw|ConvertFrom-Json
Write-Output "$($result.status): $($result.error)"
if($process.ExitCode -ne 0 -or $result.status -ne 'PASS_LEVEL26_CANDIDATE'){exit 1}
