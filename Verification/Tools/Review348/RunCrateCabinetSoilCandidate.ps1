$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review348'
$temp='E:\HOTR_BuildTemp\Review348\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW348_OUTPUT=Join-Path $evidence 'Level34Candidate.json'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$log=Join-Path $evidence 'Level34Candidate.log'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level34CrateCabinetSoil348Verification.Run -logFile "'+$log+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $env:HOTR_REVIEW348_OUTPUT)){throw "Crate/cabinet/Soil candidate check failed: $($process.ExitCode); see $log"}
$result=Get-Content -LiteralPath $env:HOTR_REVIEW348_OUTPUT -Raw|ConvertFrom-Json
if($result.status -ne 'PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE'){throw "$($result.status): $($result.error)"}
Write-Output "$($result.status) actions=$($result.path.Count) movesLeft=$($result.terminalMoves)"
