$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review329'
$temp='E:\HOTR_BuildTemp\Review329\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force | Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$env:HOTR_REVIEW329_OUTPUT=Join-Path $evidence 'Level20SafeCandidate.json'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$arguments='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod HeartOfTheRain.Verification.Level20Safe329Verification.Run -logFile "'+(Join-Path $evidence 'Level20SafeCandidate.log')+'"'
$process=Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
if($process.ExitCode -ne 0 -or -not (Test-Path $env:HOTR_REVIEW329_OUTPUT)){throw "Unity candidate test failed: exit $($process.ExitCode)"}
$report=Get-Content $env:HOTR_REVIEW329_OUTPUT -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL20_SAFE_CANDIDATE'){throw $report.error}
Write-Output "$($report.status) checks=$($report.checks) swaps=$($report.openingSwaps) coins=$($report.coins) boxes=$($report.boxes)"
