$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence = Join-Path $root 'Verification\Evidence\Review322'
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$project = Join-Path $root 'Unity'
$env:TEMP = 'E:\HOTR_BuildTemp\Review322\Temp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
$checks = @(
    @{Name='Level16Integrated'; Method='HeartOfTheRain.Verification.Level16Ghost322Verification.Run'; Variable='HOTR_REVIEW322_OUTPUT'; Report='Level16Integrated.json'; Expected='PASS_LOCAL_LEVEL16_INTEGRATED'},
    @{Name='CampaignRegression'; Method='HeartOfTheRain.Verification.Campaign277Verification.Run'; Variable='HOTR_REVIEW277_CAMPAIGN_OUTPUT'; Report='CampaignRegression.json'; Expected='PASS_CAMPAIGN_LOGIC'},
    @{Name='VersionedLevels117'; Method='HeartOfTheRain.Verification.VersionedLevel117Verification.Run'; Variable='HOTR_VERSIONED_LEVEL_OUTPUT'; Report='VersionedLevels117.json'; Expected='PASS_VERSIONED_LEVEL117'},
    @{Name='GraphicsGuard117'; Method='HeartOfTheRain.Verification.LegacyGraphicsBuildGuard117Verification.Run'; Variable='HOTR_GRAPHICS_GUARD117_OUTPUT'; Report='GraphicsGuard117.json'; Expected='PASS_LEGACY_GRAPHICS_BUILD_GUARD117'},
    @{Name='ObstacleIntroduction98'; Method='HeartOfTheRain.Verification.ObstacleIntroduction98Verification.Run'; Variable='HOTR_REVIEW98_OUT'; Report='ObstacleIntroduction98.json'; Expected='PASS_NATIVE_OBSTACLE_INTRODUCTION98_RULES'}
)
foreach ($check in $checks) {
    $output = if ($check.Name -in @('VersionedLevels117','GraphicsGuard117','ObstacleIntroduction98')) { $evidence } else { Join-Path $evidence $check.Report }
    [Environment]::SetEnvironmentVariable($check.Variable,$output,'Process')
    $report = Join-Path $evidence $check.Report
    if (Test-Path -LiteralPath $report) { Move-Item -LiteralPath $report -Destination ($report + '.before322') -Force }
    $log = Join-Path $evidence ($check.Name + '.log')
    $arguments = '-batchmode -nographics -quit -projectPath "' + $project + '" -executeMethod ' + $check.Method + ' -logFile "' + $log + '"'
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report)) { throw "$($check.Name) did not produce a passing Unity report; exit $($process.ExitCode)" }
    $result = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
    if ($result.status -ne $check.Expected) { throw "$($check.Name): $($result.status) $($result.error)" }
    Write-Output "$($check.Name): $($result.status)"
    [Environment]::SetEnvironmentVariable($check.Variable,$null,'Process')
}
