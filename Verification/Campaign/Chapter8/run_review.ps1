param(
    [ValidateSet('Verify','Routes','Openings','Replay','Player','Frontier','Motion','Generators','Reservoir')][string]$Stage = 'Verify',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$RetrySeeds
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root 'Unity'
$work = Join-Path $root '.verification-cache/Chapter8'
$output = Join-Path $work $Stage
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/UPM", "$work/GI" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER8_SCREEN_LEVELS = $Levels
$env:HOTR_CHAPTER8_LEVELS = $Levels
$env:HOTR_CHAPTER8_ROUTES = "$work/Routes"
$env:HOTR_CHAPTER8_PLAYBACK = if ($Stage -eq 'Replay') { "$work/Routes" }
$env:HOTR_CHAPTER8_FAST_REVIEW = if ($Stage -eq 'Replay') { '1' }
$env:HOTR_CHAPTER8_SEARCH_MS = $SearchMilliseconds
$env:HOTR_CHAPTER8_RETRY_ROUTES = if ($RetrySeeds) { '1' }
$env:HOTR_RESERVOIR_LEVEL356 = if ($Stage -eq 'Reservoir') { '1' }
$env:HOTR_CHAPTER5_EFFECTS = if ($Stage -eq 'Reservoir') { '1' }
$archive = Join-Path $PSScriptRoot 'WinningReplays.zip'
if ($Stage -in 'Routes','Replay','Motion' -and (Test-Path -LiteralPath $archive) -and
    !(Test-Path -LiteralPath "$work/Routes/Level351.json")) {
    Expand-Archive -LiteralPath $archive -DestinationPath "$work/Routes"
}
$method = @{
    Verify = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.VerifyChapterEight'
    Routes = 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterEight'
    Openings = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEight'
    Replay = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEight'
    Player = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.SampleChapterEight'
    Frontier = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEightFrontier'
    Motion = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEightMotion'
    Generators = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterEightGenerators'
    Reservoir = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterFiveEffects'
}[$Stage]
if ($Stage -eq 'Openings') {
    $files = @(Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C08_L*.json")
    if ($files.Count -ne 50) { throw 'Expected 50 Chapter 8 definitions.' }
    $hashes = [ordered]@{}
    foreach ($file in $files) { $hashes[$file.Name] = (Get-FileHash $file.FullName).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText("$output/LevelInputs.json", ($hashes | ConvertTo-Json))
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode', '-projectPath', $project, '-giCustomCacheLocation', "$work/GI",
    '-logFile', "$output/Unity.log", '-executeMethod', $method)
if ($Stage -in 'Verify','Routes','Player') { $options += '-nographics' }
if ($Stage -in 'Verify','Player') { $options += '-quit' }
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
