$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence=Join-Path $root 'Verification\Evidence\Review333\Integrated'
$temp='E:\HOTR_BuildTemp\Review333\Temp'
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$env:TEMP=$temp;$env:TMP=$temp
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$checks=@(
    @{Name='Level23Model';Method='HeartOfTheRain.Verification.Level23VioletCabinetFloor333Verification.Run';Env='HOTR_REVIEW333_OUTPUT';Expected='PASS_LEVEL23_CANDIDATE';Directory=$false},
    @{Name='Campaign';Method='HeartOfTheRain.Verification.Campaign277Verification.Run';Env='HOTR_REVIEW277_CAMPAIGN_OUTPUT';Expected='PASS_CAMPAIGN_LOGIC';Directory=$false},
    @{Name='VersionedLevels';Report='VersionedLevels117.json';Method='HeartOfTheRain.Verification.VersionedLevel117Verification.Run';Env='HOTR_VERSIONED_LEVEL_OUTPUT';Expected='PASS_VERSIONED_LEVEL117';Directory=$true},
    @{Name='GraphicsGuard';Report='GraphicsGuard117.json';Method='HeartOfTheRain.Verification.LegacyGraphicsBuildGuard117Verification.Run';Env='HOTR_GRAPHICS_GUARD117_OUTPUT';Expected='PASS_LEGACY_GRAPHICS_BUILD_GUARD117';Directory=$true},
    @{Name='ObstacleIntroduction';Report='ObstacleIntroduction98.json';Method='HeartOfTheRain.Verification.ObstacleIntroduction98Verification.Run';Env='HOTR_REVIEW98_OUT';Expected='PASS_NATIVE_OBSTACLE_INTRODUCTION98_RULES';Directory=$true}
)
foreach($check in $checks){
    $report=Join-Path $evidence $(if($check.Report){$check.Report}else{$check.Name+'.json'})
    [Environment]::SetEnvironmentVariable($check.Env,$(if($check.Directory){$evidence}else{$report}),'Process')
    $log=Join-Path $evidence ($check.Name+'.log')
    $args='-batchmode -nographics -quit -projectPath "'+(Join-Path $root 'Unity')+'" -executeMethod '+$check.Method+' -logFile "'+$log+'"'
    $process=Start-Process -FilePath $unity -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
    if($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report)){throw "$($check.Name) Unity run failed: $($process.ExitCode); see $log"}
    $result=Get-Content -LiteralPath $report -Raw|ConvertFrom-Json
    if($result.status -ne $check.Expected){throw "$($check.Name): $($result.status) $($result.error)"}
    Write-Output "$($check.Name): $($result.status)"
    [Environment]::SetEnvironmentVariable($check.Env,$null,'Process')
}
