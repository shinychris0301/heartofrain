param(
    [ValidateSet('Campaign','Retries','Capture')]
    [string]$Mode = 'Campaign',
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
if ([IO.Path]::GetPathRoot($root) -ne 'F:\') { throw 'Use the F: workspace.' }
$work = Join-Path $root '.verification-cache/SeekerReview'
$env:TEMP = $env:TMP = $env:TMPDIR = "$work/Temp"
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$giCache = Join-Path $work 'GI'
New-Item -ItemType Directory -Force -Path $env:TEMP,$env:UPM_CACHE_ROOT,$giCache | Out-Null
$project = Join-Path $root 'Unity'
$log = Join-Path $work "Unity-$Mode.log"
$arguments = @('-batchmode','-projectPath',('"{0}"' -f $project),'-logFile',('"{0}"' -f $log),
    '-giCustomCacheLocation',('"{0}"' -f $giCache),'-job-worker-count','3','-executeMethod')
if ($Mode -eq 'Capture') {
    $arguments += 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureSeeker455'
} else {
    $archive = Join-Path $PSScriptRoot 'Routes/VerifiedRoutes.zip'
    $expected = (Get-Content "$PSScriptRoot/Routes/VerifiedSummary.json" -Raw | ConvertFrom-Json).sha256
    if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne $expected) { throw 'Route archive hash differs.' }
    $env:HOTR_SEEKER_ROUTES = Join-Path $work "Replays-$expected"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (!(Test-Path -LiteralPath $env:HOTR_SEEKER_ROUTES)) {
        [IO.Compression.ZipFile]::ExtractToDirectory($archive,$env:HOTR_SEEKER_ROUTES)
    }
    $env:HOTR_SEEKER_RETRIES = if ($Mode -eq 'Retries') { '1' } else { '0' }
    $env:HOTR_SEEKER_TARGET_OUTPUT = Join-Path $PSScriptRoot "Unity$Mode.json"
    $arguments += @('HeartOfTheRain.Verification.SeekerTargetPriorityVerification.Run','-nographics')
}
$process = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) { throw "Editor failed. See $log" }
if ($Mode -eq 'Capture') {
    Select-String -Path $log -Pattern 'SEEKER455_OK'
} else {
    Get-Content $env:HOTR_SEEKER_TARGET_OUTPUT -Raw | ConvertFrom-Json |
        Select-Object status,checks,levels,runs,inputs,seekerActivations,flights
}
