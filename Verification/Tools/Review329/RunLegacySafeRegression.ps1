$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review329'
$temp='E:\HOTR_BuildTemp\Review329\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force | Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$checks=@(
    @{Name='Level10Safe';Method='HeartOfTheRain.Verification.Level10Safe280Verification.Run';Env='HOTR_REVIEW280_LEVEL10_OUTPUT';Expected='PASS_LEVEL10_SAFE_MODEL'},
    @{Name='Level15Vault';Method='HeartOfTheRain.Verification.Level15Candidate321Verification.Run';Env='HOTR_REVIEW321_OUTPUT';Expected='PASS_LEVEL15_LOCAL_INTEGRATED'},
    @{Name='Campaign';Method='HeartOfTheRain.Verification.Campaign277Verification.Run';Env='HOTR_REVIEW277_CAMPAIGN_OUTPUT';Expected='PASS_CAMPAIGN_LOGIC'}
)
foreach($check in $checks){
    $report=Join-Path $evidence ($check.Name+'.json')
    [Environment]::SetEnvironmentVariable($check.Env,$report,'Process')
    $log=Join-Path $evidence ($check.Name+'.log')
    $args='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod '+$check.Method+' -logFile "'+$log+'"'
    $process=Start-Process -FilePath $unity -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
    if($process.ExitCode -ne 0 -or -not (Test-Path $report)){throw "$($check.Name) Unity run failed: $($process.ExitCode)"}
    $result=Get-Content $report -Raw|ConvertFrom-Json
    if($result.status -ne $check.Expected){throw "$($check.Name): $($result.status) $($result.error)"}
    Write-Output "$($check.Name): $($result.status)"
    [Environment]::SetEnvironmentVariable($check.Env,$null,'Process')
}
