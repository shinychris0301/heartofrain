param(
    [ValidateSet('Forward','Guided','Capsules','Settlement','FishSearch','Routes4','Routes5')][string]$Stage = 'Forward',
    [string]$Levels = '',
    [int]$SearchMilliseconds = 22000,
    [switch]$VerifyOnly,
    [switch]$StandardOnly,
    [switch]$Sync
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$source = Join-Path $root 'Unity'
$project = if ($Stage -in @('Forward','Capsules','Guided','Settlement')) { 'F:/HOTR_BuildTemp/Chapter4PlayerReview/PlayerModelUnity' } else { 'F:/HOTR_BuildTemp/Chapter5Routes/Unity' }
$work = 'F:/HOTR_BuildTemp/Levels151_250Playtest'
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
if (Test-Path -LiteralPath "$project/Temp/UnityLockfile") {
    $running = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object {
        $_.CommandLine -and $_.CommandLine.Replace('\','/').Contains($project)
    }
    if ($running) { throw "Isolated project is in use: $project" }
}
New-Item -ItemType Directory -Force "$work/Temp","$work/GI","$work/Forward","$project/Assets/Review/Editor","$project/Packages","$project/ProjectSettings" | Out-Null
if ($Sync) {
    & robocopy "$source/Assets" "$project/Assets" '*.cs' '*.cs.meta' '*.asmdef' '*.asmdef.meta' '*.asmref' '*.asmref.meta' '*.rsp' '*.dll' /S /XD 'StreamingAssets' /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Runtime source copy failed: $LASTEXITCODE" }
    Copy-Item "$source/Assets/HeartOfTheRain/M47/Data/Levels/C0[45]_L*.json" "$project/Assets/HeartOfTheRain/M47/Data/Levels/" -Force
    Copy-Item "$source/Packages/*.json" "$project/Packages/" -Force
    Copy-Item "$source/ProjectSettings/ProjectVersion.txt" "$project/ProjectSettings/" -Force
    Copy-Item "$PSScriptRoot/../Chapter4/PlayerReview/ChapterFourPlayerProbe.cs" "$project/Assets/Review/" -Force
    if (Test-Path "$PSScriptRoot/ForwardAttempts.cs") {
        Copy-Item "$PSScriptRoot/ForwardAttempts.cs" "$project/Assets/Review/Editor/" -Force
    }
    if ($Stage -eq 'FishSearch') {
        Copy-Item "$PSScriptRoot/FishAndGhostSearch.cs" "$project/Assets/Review/Editor/" -Force
    }
    if ($Stage -eq 'Settlement') {
        Copy-Item "$PSScriptRoot/AttemptSettlement.cs" "$project/Assets/Review/Editor/" -Force
        $preLevelAssets = 'Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset'
        Copy-Item -LiteralPath "$source/$preLevelAssets","$source/$preLevelAssets.meta" -Destination "$project/Assets/HeartOfTheRain/App/PreLevel/" -Force
    }
}
$env:TEMP = "$work/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Preparation/UPM'
$env:HOTR_100_ATTEMPTS = "$work/Forward"
$env:HOTR_100_LEVELS = $Levels
$method = 'HeartOfTheRain.Verification.ForwardAttempts.Run'
if ($Stage -eq 'Guided') {
    $method = 'HeartOfTheRain.Verification.ForwardAttempts.GuidedWins'
}
if ($Stage -eq 'Capsules') {
    $method = 'HeartOfTheRain.Verification.ForwardAttempts.ReservoirObstructions'
}
if ($Stage -eq 'Settlement') {
    $env:HOTR_100_SETTLEMENT = "$work/Settlement-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmss'))"
    $method = 'HeartOfTheRain.Verification.AttemptSettlement.Run'
}
if ($Stage -eq 'FishSearch') {
    $env:HOTR_FISH_SEARCH = $work
    $method = 'HeartOfTheRain.Verification.FishAndGhostSearch.Run'
}
if ($Stage -in @('Routes4','Routes5')) {
    $chapter = if ($Stage -eq 'Routes4') { 4 } else { 5 }
    $dest = "$work/Routes$chapter"
    New-Item -ItemType Directory -Force $dest | Out-Null
    foreach ($replay in Get-ChildItem "$PSScriptRoot/../Chapter$chapter/Replays" -Filter 'Level*.json') {
        if (!(Test-Path -LiteralPath "$dest/$($replay.Name)")) { Copy-Item -LiteralPath $replay.FullName -Destination $dest }
    }
    if ($chapter -eq 5 -and $VerifyOnly -and !$StandardOnly) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::OpenRead("$PSScriptRoot/Chapter5RetryReplays.zip")
        try {
            foreach ($entry in $archive.Entries) {
                if ($entry.FullName -notmatch '^Level\d{3}-\d{6}\.json$') { throw "Unexpected retry replay name: $($entry.FullName)" }
                $replayPath = Join-Path $dest $entry.FullName
                if (!(Test-Path -LiteralPath $replayPath)) {
                    [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$replayPath)
                }
            }
        } finally { $archive.Dispose() }
    }
    $prefix = "HOTR_CHAPTER${chapter}_"
    if ($VerifyOnly) {
        $first = ($chapter - 1) * 50 + 1
        & "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $dest -Levels ($first..($chapter*50)) -StandardOnly:$StandardOnly
    }
    [Environment]::SetEnvironmentVariable($prefix+'ROUTES',$dest)
    [Environment]::SetEnvironmentVariable($prefix+'RETRY_ROUTES',$(if ($StandardOnly) { '0' } else { '1' }))
    [Environment]::SetEnvironmentVariable($prefix+'SEARCH_MS',"$SearchMilliseconds")
    [Environment]::SetEnvironmentVariable($prefix+'VERIFY_ONLY',$(if ($VerifyOnly) { '1' } else { '0' }))
    [Environment]::SetEnvironmentVariable($prefix+'LEVELS',$Levels)
    $method = if ($chapter -eq 4) { 'HeartOfTheRain.Verification.ChapterFourPlayability.Run' } else { 'HeartOfTheRain.Verification.ChapterFourPlayability.RunChapterFive' }
}
$prefix = if ($StandardOnly) { "$($Stage)Standard" } else { $Stage }
$log = "$work/$prefix-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmss')).log"
$arguments = @('-batchmode','-nographics','-projectPath',$project,'-giCustomCacheLocation',"$work/GI",'-logFile',$log,'-executeMethod',$method)
$worker = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru
Write-Output "Unity $($worker.Id) $log"
$worker.WaitForExit()
exit $worker.ExitCode
