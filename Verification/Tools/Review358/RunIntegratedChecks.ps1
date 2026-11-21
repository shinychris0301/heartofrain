param([switch]$OnlyObstacleIntroduction)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$evidence = Join-Path $root 'Verification\Evidence\Review358\Integrated'
$temp = 'E:\HOTR_BuildTemp\Review358\IntegratedTemp'
New-Item -ItemType Directory -Path $evidence, $temp -Force | Out-Null
$env:TEMP = $temp
$env:TMP = $temp
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$checks = @(
    @{Name='Campaign';Method='HeartOfTheRain.Verification.Campaign277Verification.Run';Env='HOTR_REVIEW277_CAMPAIGN_OUTPUT';Expected='PASS_CAMPAIGN_LOGIC';Directory=$false},
    @{Name='VersionedLevels';Method='HeartOfTheRain.Verification.VersionedLevel117Verification.Run';Env='HOTR_VERSIONED_LEVEL_OUTPUT';Expected='PASS_VERSIONED_LEVEL117';Directory=$true},
    @{Name='GraphicsGuard';Method='HeartOfTheRain.Verification.LegacyGraphicsBuildGuard117Verification.Run';Env='HOTR_GRAPHICS_GUARD117_OUTPUT';Expected='PASS_LEGACY_GRAPHICS_BUILD_GUARD117';Directory=$true},
    @{Name='ObstacleIntroduction';Method='HeartOfTheRain.Verification.ObstacleIntroduction98Verification.Run';Env='HOTR_REVIEW98_OUT';Expected='PASS_NATIVE_OBSTACLE_INTRODUCTION98_RULES';Directory=$true}
)
foreach ($check in $checks) {
    if ($OnlyObstacleIntroduction -and $check.Name -ne 'ObstacleIntroduction') { continue }
    $report = Join-Path $evidence ($check.Name + '.json')
    [Environment]::SetEnvironmentVariable($check.Env, $(if ($check.Directory) { $evidence } else { $report }), 'Process')
    $log = Join-Path $evidence ($check.Name + '.log')
    $arguments = '-batchmode -nographics -quit -projectPath "' + (Join-Path $root 'Unity') + '" -executeMethod ' + $check.Method + ' -logFile "' + $log + '"'
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
    if ($process.ExitCode -ne 0) { throw "$($check.Name) Unity run failed: $($process.ExitCode); see $log" }
    $actual = Join-Path $evidence $(switch ($check.Name) {
        'Campaign' {'Campaign.json'}
        'VersionedLevels' {'VersionedLevels117.json'}
        'GraphicsGuard' {'GraphicsGuard117.json'}
        'ObstacleIntroduction' {'ObstacleIntroduction98.json'}
    })
    if (-not (Test-Path -LiteralPath $actual)) { throw "$($check.Name) report missing: $actual" }
    $result = Get-Content -LiteralPath $actual -Raw | ConvertFrom-Json
    if ($result.status -ne $check.Expected) { throw "$($check.Name): $($result.status) $($result.error)" }
    Write-Output "$($check.Name): $($result.status)"
    [Environment]::SetEnvironmentVariable($check.Env, $null, 'Process')
}
