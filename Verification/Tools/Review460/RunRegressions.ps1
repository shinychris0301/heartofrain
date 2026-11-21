$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$work = Join-Path $root '.verification-cache\Review460\NativeRegression'
$out = Join-Path $root 'Verification\Evidence\GoldenHeart\Review460\Regressions'
$editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$env:TEMP = Join-Path $work 'Temp'
$env:TMP = $env:TEMP
$cases = @(
    @{name='SavedDefinitions'; method='VersionedLevel117Verification'; variable='HOTR_VERSIONED_LEVEL_OUTPUT'; report='VersionedLevels117.json'},
    @{name='Level46'; method='LevelFortySix459Verification'; variable='HOTR_REVIEW459_NATIVE_OUTPUT'; report='NativeChecks.json'},
    @{name='Level45'; method='LevelFortyFive458Verification'; variable='HOTR_REVIEW458_NATIVE_OUTPUT'; report='NativeChecks.json'},
    @{name='FloorAndCrates'; method='LevelThirtyEight450Verification'; variable='HOTR_REVIEW450_NATIVE_OUTPUT'; report='NativeChecks.json'},
    @{name='SpiritBoxes'; method='LevelThirtyThree445Verification'; variable='HOTR_REVIEW445_NATIVE_OUTPUT'; report='NativeChecks.json'}
)
New-Item -ItemType Directory -Force $env:TEMP | Out-Null
foreach ($case in $cases) {
    $dir = Join-Path $out $case.name
    New-Item -ItemType Directory -Force $dir | Out-Null
    [Environment]::SetEnvironmentVariable($case.variable, $dir, 'Process')
    $started = Get-Date
    $args = '-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+
        '" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+
        '" -executeMethod HeartOfTheRain.Verification.'+$case.method+
        '.Run -logFile "'+(Join-Path $dir 'Native.log')+'"'
    $process = Start-Process -FilePath $editor -ArgumentList $args -WindowStyle Hidden -Wait -PassThru
    $reportPath = Join-Path $dir $case.report
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $reportPath) -or (Get-Item -LiteralPath $reportPath).LastWriteTime -lt $started) {
        throw ('Regression did not produce a passing fresh report: '+$case.name)
    }
    $result = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
    if ($result.status -notlike 'PASS_*' -or $result.error) {
        throw ('Regression failed: '+$case.name+' '+$result.error)
    }
    "$($case.name) $($result.status)"
}
