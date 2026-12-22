param([ValidateSet("Verify", "Openings", "Play", "Routes", "Regression")][string]$Stage = "Verify")
$ErrorActionPreference = "Stop"
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $root "Unity"
$work = "F:/HOTR_BuildTemp/Chapter5Campaign"
$output = Join-Path $work $Stage
$editor = "C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe"
New-Item -ItemType Directory -Force $output,"$work/GI","$work/UPM","$work/Temp" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$render = $Stage -in "Openings","Play"
$env:HOTR_CHAPTER5_OPENINGS = if ($render) { "1" }
$env:HOTR_CHAPTER5_PLAYBACK = if ($Stage -eq "Play") { $output }
if ($Stage -in 'Play','Routes') {
    Copy-Item "$PSScriptRoot/Replays/Level*.json" $output -Force
    & "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $output -Levels (201..250) -StandardOnly
}
$base = "HeartOfTheRain.Verification.ChapterTwoDraftVerification."
$method = @{Verify="VerifyChapterFive"; Openings="CaptureChapterFive"; Play="CaptureChapterFive"; Regression="VerifyChapterFour"}[$Stage]
if ($Stage -eq "Routes") {
    $env:HOTR_CHAPTER5_ROUTES = $output
    $env:HOTR_CHAPTER5_LEVELS = $null
    $env:HOTR_CHAPTER5_RETRY_ROUTES = $null
    $env:HOTR_CHAPTER5_VERIFY_ONLY = "1"
    $base = "HeartOfTheRain.Verification.ChapterFourPlayability."
    $method = "RunChapterFive"
}
$arguments = @("-batchmode","-projectPath",$project,"-giCustomCacheLocation","$work/GI","-logFile","$output/Unity.log","-executeMethod","$base$method")
if ($render) {
    $hashes = [ordered]@{}
    Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C05_L*.json" | ForEach-Object {
        $hashes[$_.Name] = (Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()
    }
    if ($hashes.Count -ne 50) { throw "Chapter 5 requires all fifty definitions." }
    [IO.File]::WriteAllText("$output/LevelInputs.json",($hashes | ConvertTo-Json))
} elseif ($Stage -eq "Routes") {
    $arguments += "-nographics"
} else {
    $arguments += "-nographics","-quit"
}
$process = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
exit $process.ExitCode
