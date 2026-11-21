$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review334'
$temp='E:\HOTR_BuildTemp\Review334\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW334_OUTPUT=Join-Path $evidence 'Level24Candidate.json'
$log=Join-Path $evidence 'Level24Candidate.log'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level24GhostCabinets334Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if(-not (Test-Path -LiteralPath $env:HOTR_REVIEW334_OUTPUT)){throw "Unity did not report; exit $($process.ExitCode)"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW334_OUTPUT -Raw|ConvertFrom-Json
Write-Output "$($result.status): $($result.error)"
if($process.ExitCode -ne 0 -or $result.status -ne 'PASS_LEVEL24_CANDIDATE'){exit 1}
