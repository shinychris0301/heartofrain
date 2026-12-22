$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../../../..").Path
$work=Join-Path $root '.verification-cache/PlayerReview451_500/Obstacles/Sheet'
$output=Join-Path $work 'Contrast'
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Close the existing Unity Editor before capture.' }
New-Item -ItemType Directory -Force $output, "$work/Temp", "$work/UPM", "$work/GI" | Out-Null
$env:TEMP=$env:TMP=$env:TMPDIR="$work/Temp"
$env:UPM_CACHE_ROOT="$work/UPM"
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT=$output
$env:HOTR_CHAPTER10_ROUTES="$output/Routes"
Expand-Archive -LiteralPath "$PSScriptRoot/../../../WinningReplays.zip" -DestinationPath $env:HOTR_CHAPTER10_ROUTES -Force
$editor='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$options=@('-batchmode','-projectPath',"$root/Unity",'-giCustomCacheLocation',"$work/GI",
    '-logFile',"$output/Unity.log",'-executeMethod',
    'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureContrast455')
$run=Start-Process -FilePath $editor -ArgumentList $options -WindowStyle Hidden -PassThru
$run.WaitForExit()
exit $run.ExitCode
