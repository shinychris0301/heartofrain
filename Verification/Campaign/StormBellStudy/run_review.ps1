param(
    [ValidateSet('Model', 'Effects', 'VaultEffects')][string]$Stage = 'Effects'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$work = Join-Path $root '.verification-cache/StormBellStudy'
$output = Join-Path $work $Stage
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/GI", "$work/UPM" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$method = @{
    Effects = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEightEffects'
    VaultEffects = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEightVaultEffects'
    Model = 'HeartOfTheRain.Verification.ChapterEightObstacleReview.Run'
}[$Stage]
if ($Stage -eq 'VaultEffects') {
    $env:HOTR_CHAPTER8_VAULT_ROUTES = "$work/VaultRoutes"
    Expand-Archive -LiteralPath "$root/Verification/Campaign/Chapter8/WinningReplays.zip" `
        -DestinationPath $env:HOTR_CHAPTER8_VAULT_ROUTES -Force
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode', '-projectPath', "$root/Unity", '-giCustomCacheLocation', "$work/GI",
    '-logFile', "$output/Unity.log", '-executeMethod', $method)
if ($Stage -eq 'Model') { $options += '-nographics', '-quit' }
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
