param(
    [ValidateSet('Verify','Openings','Previews','Effects','Routes','Play','Regression')][string]$Stage = 'Verify',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$RetrySeeds,
    [string]$RunName = ''
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root 'Unity'
$work = 'F:/HOTR_BuildTemp/Chapter6Campaign'
$output = Join-Path $work $Stage
if ($RunName) {
    if ($RunName -notmatch '^[A-Za-z0-9_-]+$') { throw 'Use a single folder name for the run.' }
    $output = Join-Path $work $RunName
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
New-Item -ItemType Directory -Force $output,"$work/Temp" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CAMPAIGN_GOAL_PREVIEWS = if ($Stage -eq 'Previews') { '1' }
$env:HOTR_CHAPTER6_SCREEN_LEVELS = $Levels
$env:HOTR_CHAPTER6_LEVELS = $Levels
$env:HOTR_CHAPTER6_SPROUT = if ($Stage -eq 'Effects') { '1' }
$env:HOTR_CHAPTER6_OPENINGS = if ($Stage -in 'Effects','Openings','Play') { '1' }
$env:HOTR_CHAPTER6_PLAYBACK = if ($Stage -eq 'Play') { "$work/Routes" }
$env:HOTR_CHAPTER6_FAST_REVIEW = if ($Stage -eq 'Play') { '1' }
$env:HOTR_CHAPTER6_ROUTES = "$work/Routes"
$env:HOTR_CHAPTER6_SEARCH_MS = "$SearchMilliseconds"
$env:HOTR_CHAPTER6_RETRY_ROUTES = if ($Stage -eq 'Routes' -and $RetrySeeds) { '1' }
if ($Stage -in 'Play','Routes') {
    $retained = "$work/RetainedRoutes"
    Expand-Archive -LiteralPath "$PSScriptRoot/StandardReplays.zip" -DestinationPath $retained -Force
    if ($Stage -eq 'Routes' -and $RetrySeeds) {
        Expand-Archive -LiteralPath "$PSScriptRoot/RetryReplays.zip" -DestinationPath $retained -Force
    }
    & "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $retained -Levels (251..300) -StandardOnly:(!$RetrySeeds -or $Stage -eq 'Play')
    if ($Stage -eq 'Play') { $env:HOTR_CHAPTER6_PLAYBACK = $retained }
    if ($Stage -eq 'Routes') {
        $env:HOTR_CHAPTER6_ROUTES = $retained
        $env:HOTR_CHAPTER6_VERIFY_ONLY = '1'
    }
}
$class = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification'
$method = @{
    Verify = "$class.VerifyChapterSix"
    Regression = "$class.VerifyBeforeChapterSix"
    Routes = 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterSix'
    Openings = "$class.CaptureChapterSix"
    Previews = "$class.CaptureCampaignGoalPreviews"
    Play = "$class.CaptureChapterSix"
    Effects = "$class.CaptureChapterSix"
}[$Stage]
$arguments = @('-batchmode','-projectPath',$project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-logFile',"$output/Unity.log",'-executeMethod',$method)
if ($Stage -in 'Verify','Regression') { $arguments += '-nographics','-quit' }
if ($Stage -eq 'Routes') { $arguments += '-nographics' }
if ($Stage -eq 'Regression') {
    $env:HOTR_CHAPTER6_REGRESSION = "$output/Routes"
    New-Item -ItemType Directory -Force $env:HOTR_CHAPTER6_REGRESSION | Out-Null
    Copy-Item "$PSScriptRoot/../Chapter4/Replays/Level*.json","$PSScriptRoot/../Chapter5/Replays/Level*.json" -Destination $env:HOTR_CHAPTER6_REGRESSION
    Expand-Archive -LiteralPath "$PSScriptRoot/../Levels151_250Playtest/Chapter5RetryReplays.zip" -DestinationPath $env:HOTR_CHAPTER6_REGRESSION -Force
    & "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $env:HOTR_CHAPTER6_REGRESSION -Levels (151..250)
}
if ($Stage -eq 'Openings') {
    $hashes = [ordered]@{}
    Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C06_L*.json" | ForEach-Object {
        $hashes[$_.Name] = (Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()
    }
    if ($hashes.Count -ne 50) { throw 'Expected all 50 Chapter 6 definitions.' }
    [IO.File]::WriteAllText("$output/LevelInputs.json",($hashes | ConvertTo-Json))
}
$run = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
