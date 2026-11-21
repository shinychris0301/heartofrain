$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review330'
$temp='E:\HOTR_BuildTemp\Review330\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW277_CAMPAIGN_OUTPUT=Join-Path $evidence 'CampaignRegression.json'
$log=Join-Path $evidence 'CampaignRegression.log'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Campaign277Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $env:HOTR_REVIEW277_CAMPAIGN_OUTPUT)){throw "Unity campaign regression failed: exit $($process.ExitCode)"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW277_CAMPAIGN_OUTPUT -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_CAMPAIGN_LOGIC'){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status)"
