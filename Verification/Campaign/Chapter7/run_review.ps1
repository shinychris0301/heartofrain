param(
    [ValidateSet('Verify','Model','Openings','Effects','Tutorial','Routes','Play','Replay','Regression')][string]$Stage = 'Verify',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$RetrySeeds,
    [switch]$Search
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root 'Unity'
$work = Join-Path $root '.verification-cache/Chapter7'
$output = Join-Path $work $Stage
New-Item -ItemType Directory -Force $output,"$work/Temp" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER7_SCREEN_LEVELS = $Levels
$env:HOTR_CHAPTER7_LEVELS = $Levels
$env:HOTR_CHAPTER7_ROUTES = $output
$env:HOTR_CHAPTER7_PLAYBACK = if ($Stage -eq 'Replay') { "$work/Routes" }
$env:HOTR_CHAPTER7_FAST_REVIEW = if ($Stage -eq 'Replay') { '1' }
$env:HOTR_CHAPTER7_SEARCH_MS = $SearchMilliseconds
$env:HOTR_CHAPTER7_RETRY_ROUTES = if ($RetrySeeds) { '1' }
$archive = Join-Path $PSScriptRoot 'WinningReplays.zip'
if ($Stage -in 'Replay','Routes' -and !$Search -and (Test-Path -LiteralPath $archive)) {
    Expand-Archive -LiteralPath $archive -DestinationPath "$work/Routes" -Force
    $env:HOTR_CHAPTER7_VERIFY_ONLY = '1'
}
$env:HOTR_LIVE_PLAYER_LEVELS = if ($Levels) { $Levels } else { (301..350) -join ',' }
$class = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification'
$method = @{
    Verify = "$class.VerifyChapterSeven"
    Model = 'HeartOfTheRain.Verification.ChapterSevenObstacleVerification.Run'
    Openings = "$class.CaptureChapterSeven"
    Replay = "$class.CaptureChapterSeven"
    Effects = "$class.CaptureChapterSevenEffects"
    Tutorial = "$class.CaptureChapterSevenTutorial"
    Routes = 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterSeven'
    Play = "$class.PlayCurrentCampaign"
    Regression = 'HeartOfTheRain.Verification.ChapterFourPlayability.VerifyBeforeChapterSeven'
}[$Stage]
if ($Stage -eq 'Regression') {
    $env:HOTR_CHAPTER7_REGRESSION = "$output/Routes"
    New-Item -ItemType Directory -Force $env:HOTR_CHAPTER7_REGRESSION | Out-Null
    Copy-Item "$PSScriptRoot/../Chapter4/Replays/Level*.json","$PSScriptRoot/../Chapter5/Replays/Level*.json" -Destination $env:HOTR_CHAPTER7_REGRESSION
    foreach ($archive in 'Levels151_250Playtest/Chapter5RetryReplays.zip','Chapter6/StandardReplays.zip','Chapter6/RetryReplays.zip') {
        Expand-Archive -LiteralPath "$PSScriptRoot/../$archive" -DestinationPath $env:HOTR_CHAPTER7_REGRESSION -Force
    }
    & "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $env:HOTR_CHAPTER7_REGRESSION
}
if ($Stage -eq 'Openings') {
    $files = @(Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C07_L*.json")
    if ($files.Count -ne 50) { throw 'Expected 50 Chapter 7 definitions.' }
    $hashes = [ordered]@{}
    foreach ($file in $files) { $hashes[$file.Name] = (Get-FileHash $file.FullName).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText("$output/LevelInputs.json", ($hashes | ConvertTo-Json))
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode','-projectPath',$project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-logFile',"$output/Unity.log",'-executeMethod',$method)
if ($Stage -in 'Verify','Model','Regression') { $options += '-nographics','-quit' }
if ($Stage -eq 'Routes') { $options += '-nographics' }
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
