param(
    [Parameter(Mandatory)][string]$ReplayDirectory,
    [Parameter(Mandatory)][string]$Levels,
    [Parameter(Mandatory)][string]$RunName,
    [switch]$TerminalCapture
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$project = Join-Path $root 'Unity'
$replays = (Resolve-Path $ReplayDirectory).Path
if ($RunName -notmatch '^[A-Za-z0-9_-]+$') { throw 'Choose a single run folder name.' }
$numbers = $Levels.Split(',') | ForEach-Object { [int]$_ }
foreach ($number in $numbers) {
    if ($number -lt 251 -or $number -gt 300 -or !(Test-Path "$replays/Level$number.json")) {
        throw "Missing Chapter 6 replay for level $number."
    }
}
$output = "F:/HOTR_BuildTemp/Chapter6PlayerReview/$RunName"
New-Item -ItemType Directory -Force "$output/Temp" | Out-Null
$env:TEMP = "$output/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER6_OPENINGS = '1'
$env:HOTR_CHAPTER6_FAST_REVIEW = '1'
$env:HOTR_CHAPTER6_TERMINAL_CAPTURE = if ($TerminalCapture) { '1' } else { '0' }
$env:HOTR_CHAPTER6_SCREEN_LEVELS = $numbers -join ','
$env:HOTR_CHAPTER6_PLAYBACK = $replays
if ($TerminalCapture) {
    $sources=[ordered]@{}
    foreach ($relative in @('M46/Runtime/BoardModel.cs','M46/Runtime/LivePowerPlan.cs','M48/Runtime/ChapterSixMummyRules.cs')) {
        $sources[$relative]=(Get-FileHash -LiteralPath "$project/Assets/HeartOfTheRain/$relative").Hash.ToLowerInvariant()
    }
    [IO.File]::WriteAllText("$output/ModelInputs.json",($sources | ConvertTo-Json))
}
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$arguments = @('-batchmode','-projectPath',$project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-logFile',"$output/Unity.log",'-executeMethod','HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterSix')
$run = Start-Process $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
