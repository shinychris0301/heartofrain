param(
    [ValidateSet('Verify','Routes','Openings','Replay','Cards','Frontier','Motion','Mechanics','Regression','Wide','Tutorials')][string]$Stage = 'Verify',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$RetrySeeds
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root 'Unity'
$work = Join-Path $root '.verification-cache/Chapter9'
$output = Join-Path $work $Stage
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/UPM", "$work/GI" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER9_SCREEN_LEVELS = $Levels
$env:HOTR_CHAPTER9_LEVELS = $Levels
$env:HOTR_CHAPTER9_ROUTES = "$work/Routes"
$env:HOTR_CHAPTER9_PLAYBACK = if ($Stage -in 'Replay','Wide') { "$work/Routes" }
$env:HOTR_CHAPTER9_FAST_REVIEW = if ($Stage -in 'Replay','Wide') { '1' }
if ($Stage -eq 'Wide') { $env:HOTR_CHAPTER9_SCREEN_LEVELS = '410,430' }
$env:HOTR_CHAPTER9_SEARCH_MS = $SearchMilliseconds
$env:HOTR_CHAPTER9_RETRY_ROUTES = if ($RetrySeeds) { '1' }
$env:HOTR_CHAPTER9_CARDS = if ($Stage -eq 'Cards') { '1' }
if ($Stage -eq 'Cards' -and !$Levels) { $env:HOTR_CHAPTER9_SCREEN_LEVELS = '401,405' }
$archive = Join-Path $PSScriptRoot 'WinningReplays.zip'
if ($Stage -in 'Routes','Replay','Motion','Wide' -and (Test-Path -LiteralPath $archive) -and
    !(Test-Path -LiteralPath "$work/Routes/Level401.json")) {
    Expand-Archive -LiteralPath $archive -DestinationPath "$work/Routes"
}
if ($Stage -eq 'Regression') {
    $env:HOTR_CHAPTER9_REGRESSION = "$output/Routes"
    foreach ($chapter in 7,8) {
        Expand-Archive -LiteralPath "$PSScriptRoot/../Chapter$chapter/WinningReplays.zip" -DestinationPath $env:HOTR_CHAPTER9_REGRESSION -Force
    }
}
$method = @{
    Regression = 'HeartOfTheRain.Verification.ChapterFourPlayability.VerifyBeforeChapterNine'
    Verify = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.VerifyChapterNine'
    Routes = 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterNine'
    Openings = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNine'
    Replay = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNine'
    Wide = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNine'
    Cards = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNine'
    Tutorials = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureNineTutorials'
    Frontier = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNineFrontier'
    Motion = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterNineMotion'
    Mechanics = 'HeartOfTheRain.Verification.ChapterNineMechanicsReview.Run'
}[$Stage]
if ($Stage -eq 'Openings') {
    $files = @(Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C09_L*.json")
    if ($files.Count -ne 50) { throw 'Expected 50 Chapter 9 definitions.' }
    $hashes = [ordered]@{}
    foreach ($file in $files) { $hashes[$file.Name] = (Get-FileHash $file.FullName).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText("$output/LevelInputs.json", ($hashes | ConvertTo-Json))
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode', '-projectPath', $project, '-giCustomCacheLocation', "$work/GI",
    '-logFile', "$output/Unity.log", '-executeMethod', $method)
if ($Stage -in 'Verify','Routes','Mechanics','Regression') { $options += '-nographics' }
if ($Stage -in 'Verify','Mechanics','Regression') { $options += '-quit' }
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
