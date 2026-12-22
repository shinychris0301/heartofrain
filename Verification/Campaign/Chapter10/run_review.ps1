param(
    [ValidateSet('Verify','Routes','Openings','Replay','Cards','Frontier','Motion','Mechanics','Regression','Wide')][string]$Stage = 'Verify',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$RetrySeeds
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root 'Unity'
$work = Join-Path $root '.verification-cache/Chapter10'
$output = Join-Path $work $Stage
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/UPM", "$work/GI" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER10_SCREEN_LEVELS = $Levels
$env:HOTR_CHAPTER10_LEVELS = $Levels
$env:HOTR_CHAPTER10_ROUTES = "$work/Routes"
$env:HOTR_CHAPTER10_PLAYBACK = if ($Stage -in 'Replay','Wide') { "$work/Routes" }
$env:HOTR_CHAPTER10_FAST_REVIEW = if ($Stage -in 'Replay','Wide') { '1' }
if ($Stage -eq 'Wide') { $env:HOTR_CHAPTER10_SCREEN_LEVELS = '455,490,495,498' }
$env:HOTR_CHAPTER10_SEARCH_MS = $SearchMilliseconds
$env:HOTR_CHAPTER10_RETRY_ROUTES = if ($RetrySeeds) { '1' }
$env:HOTR_CHAPTER10_CARDS = if ($Stage -eq 'Cards') { '1' }
if ($Stage -eq 'Cards' -and !$Levels) { $env:HOTR_CHAPTER10_SCREEN_LEVELS = '451' }
$archive = Join-Path $PSScriptRoot 'WinningReplays.zip'
if ($Stage -in 'Routes','Replay','Motion','Wide','Mechanics' -and (Test-Path -LiteralPath $archive) -and
    !(Test-Path -LiteralPath "$work/Routes/Level451.json")) {
    Expand-Archive -LiteralPath $archive -DestinationPath "$work/Routes"
}
if ($Stage -eq 'Regression') {
    $env:HOTR_CHAPTER10_REGRESSION = "$output/Routes"
    foreach ($chapter in 7,8,9) {
        Expand-Archive -LiteralPath "$PSScriptRoot/../Chapter$chapter/WinningReplays.zip" -DestinationPath $env:HOTR_CHAPTER10_REGRESSION -Force
    }
}
$method = @{
    Regression = 'HeartOfTheRain.Verification.ChapterFourPlayability.VerifyBeforeChapterTen'
    Verify = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.VerifyChapterTen'
    Routes = 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterTen'
    Openings = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTen'
    Replay = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTen'
    Wide = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTen'
    Cards = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTen'
    Frontier = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTenFrontier'
    Motion = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterTenMotion'
    Mechanics = 'HeartOfTheRain.Verification.ChapterTenMechanicsReview.Run'
}[$Stage]
if ($Stage -eq 'Openings') {
    $files = @(Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C10_L*.json")
    if ($files.Count -ne 50) { throw 'Expected 50 Chapter 10 definitions.' }
    $hashes = [ordered]@{}
    foreach ($file in $files) { $hashes[$file.Name] = (Get-FileHash $file.FullName).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText("$output/LevelInputs.json", ($hashes | ConvertTo-Json))
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode', '-projectPath', $project, '-giCustomCacheLocation', "$work/GI",
    '-logFile', "$output/Unity.log", '-executeMethod', $method)
if ($Stage -in 'Verify','Routes','Mechanics','Regression') { $options += '-nographics' }
if ($Stage -in 'Verify','Mechanics','Regression') { $options += '-quit' }
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru
$run.WaitForExit()
exit $run.ExitCode
