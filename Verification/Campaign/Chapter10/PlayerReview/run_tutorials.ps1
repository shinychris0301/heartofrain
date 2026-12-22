$ErrorActionPreference = 'Stop'
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Close the Unity Editor before running the chapter checks.' }
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$work = Join-Path $root '.verification-cache/Chapter10'
$output = Join-Path $work 'Tutorials'
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/UPM", "$work/GI" | Out-Null
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = "$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $output
$env:HOTR_CHAPTER10_TUTORIAL_ROUTES = "$output/Routes"
Expand-Archive -LiteralPath "$PSScriptRoot/../WinningReplays.zip" -DestinationPath $env:HOTR_CHAPTER10_TUTORIAL_ROUTES -Force
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options = @('-batchmode', '-projectPath', "$root/Unity", '-giCustomCacheLocation', "$work/GI",
    '-logFile', "$output/Unity.log", '-executeMethod', 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureTenTutorials')
$run = Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru
$run.WaitForExit()
Select-String -LiteralPath "$output/Unity.log" -Pattern '^CHAPTER10_|^\w+Exception:|error CS\d+:' | ForEach-Object { $_.Line }
exit $run.ExitCode
