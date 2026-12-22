param([string]$Levels='', [switch]$AttemptSeeds, [switch]$GoalAware, [switch]$Followup, [switch]$ChaptersSevenEight, [string]$RunName='',
      [string]$ReproduceLossesFrom='', [string]$Work='F:/HOTR_BuildTemp/Chapter6PlayerReview', [switch]$ComboStudy)
$ErrorActionPreference='Stop'
if ($ComboStudy) { $ChaptersSevenEight=$true; $GoalAware=$true }
if ($ChaptersSevenEight) { $AttemptSeeds = $true }
if ($Followup -and !($AttemptSeeds -and $GoalAware -and $Levels)) { throw 'Followup needs AttemptSeeds, GoalAware and the level list.' }
$env:HOTR_ATTEMPT_FOLLOWUP = if ($Followup) { '1' } else { '0' }
if (-not $RunName) {
    $RunName=if ($AttemptSeeds) { 'AttemptSeeds' } else { 'ConfiguredSeeds' }
    if ($GoalAware) { $RunName+='GoalAware' }
    if ($Followup) { $RunName+='Followup' }
    if ($ReproduceLossesFrom) { $RunName='FirstFreshLosses' }
    if ($ComboStudy) { $RunName='ComboStudy' }
}
if ($RunName -notmatch '^[A-Za-z0-9_-]+$') { throw 'Choose a single run folder name.' }
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$source=Join-Path $root 'Unity'
$project=if ($AttemptSeeds) { 'F:/HOTR_BuildTemp/Chapter6Campaign/ModelProject' } else { 'F:/HOTR_BuildTemp/Chapter6RouteStudy/Unity' }
if ($ComboStudy) { $project='F:/HOTR_BuildTemp/ComboPlayer301_400/ModelProject' }
if ([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Work)) -ne 'F:\') { throw 'Use an F: workspace for the player review.' }
$output=Join-Path $work $RunName
$running=Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $_.CommandLine -and $_.CommandLine.Replace('\','/').Contains($project)
}
if ($running) { throw 'The separate player review project is already running.' }
New-Item -ItemType Directory -Force "$project/Assets/Review/Editor","$project/Assets/HeartOfTheRain/M47/Data/Levels",
    "$project/Packages","$project/ProjectSettings","$output/Temp",$output | Out-Null
& robocopy "$source/Assets" "$project/Assets" '*.cs' '*.cs.meta' '*.asmdef' '*.asmdef.meta' '*.asmref' '*.asmref.meta' '*.rsp' '*.dll' /S /XD 'StreamingAssets' /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Runtime source copy failed ($LASTEXITCODE)." }
$chapters = if ($ChaptersSevenEight) { '07','08' } else { '06' }
foreach ($chapter in $chapters) {
    Copy-Item "$source/Assets/HeartOfTheRain/M47/Data/Levels/C${chapter}_L*.json" "$project/Assets/HeartOfTheRain/M47/Data/Levels/"
}
if ($ChaptersSevenEight) {
    $hashes = [ordered]@{}
    foreach ($chapter in $chapters) {
        Get-ChildItem "$project/Assets/HeartOfTheRain/M47/Data/Levels/C${chapter}_L*.json" |
            Sort-Object Name | ForEach-Object { $hashes[$_.Name] = (Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant() }
    }
    [IO.File]::WriteAllText("$output/LevelSources.json", ($hashes | ConvertTo-Json))
}
Copy-Item "$source/Packages/*.json" "$project/Packages/"
Copy-Item "$source/ProjectSettings/ProjectVersion.txt" "$project/ProjectSettings/"
Copy-Item "$PSScriptRoot/../../Chapter4/PlayerReview/ChapterFourPlayerProbe.cs" "$project/Assets/Review/"
Copy-Item "$PSScriptRoot/ChapterSixForwardPlayer.cs" "$project/Assets/Review/Editor/"
Copy-Item "$PSScriptRoot/VisibleGoalStrategy.cs" "$project/Assets/Review/Editor/"
$gameRoot = (Resolve-Path "$project/Assets/HeartOfTheRain").Path
$modelFiles = Get-ChildItem "$gameRoot/M46/Runtime","$gameRoot/M48/Runtime" -Filter '*.cs' -File |
    Where-Object { Select-String -LiteralPath $_.FullName -Pattern '\bclass\s+BoardModel\b' -Quiet }
$frozen = [ordered]@{}
foreach ($file in $modelFiles | Sort-Object FullName) {
    $relative = $file.FullName.Substring($gameRoot.Length + 1).Replace('\','/')
    $frozen[$relative] = (Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()
}
[IO.File]::WriteAllText("$output/ModelSources.json", ($frozen | ConvertTo-Json))
$method='HeartOfTheRain.Verification.ChapterSixForwardPlayer.Run'
if ($AttemptSeeds) {
    Copy-Item "$PSScriptRoot/AttemptSeedPlayerReview.cs" "$project/Assets/Review/Editor/"
    $env:HOTR_ATTEMPT_REVIEW_OUTPUT=$output
    $method='HeartOfTheRain.Verification.AttemptSeedPlayerReview.Run'
    if ($ChaptersSevenEight) { $method='HeartOfTheRain.Verification.AttemptSeedPlayerReview.RunChaptersSevenAndEight' }
}
if ($ReproduceLossesFrom) {
    if (!$GoalAware -or !$Levels -or $AttemptSeeds) { throw 'Specify -GoalAware, -Levels and a source cohort.' }
    $env:HOTR_FORWARD_FRESH_SOURCE=(Resolve-Path $ReproduceLossesFrom).Path
    $method='HeartOfTheRain.Verification.ChapterSixForwardPlayer.ReproduceLosses'
}
if ($ComboStudy) {
    Copy-Item "$PSScriptRoot/../../ComboReview301_400/ComboPlayerStudy.cs" "$project/Assets/Review/Editor/"
    $studyInputs = [ordered]@{}
    foreach ($file in 'ChapterFourPlayerProbe.cs','Editor/ChapterSixForwardPlayer.cs','Editor/VisibleGoalStrategy.cs','Editor/ComboPlayerStudy.cs') {
        $studyInputs[$file] = (Get-FileHash -LiteralPath "$project/Assets/Review/$file").Hash.ToLowerInvariant()
    }
    [IO.File]::WriteAllText("$output/StudyInputs.json", ($studyInputs | ConvertTo-Json))
    $method='HeartOfTheRain.Verification.ComboPlayerStudy.Run'
}
$env:HOTR_FORWARD_OUTPUT=$output
$env:HOTR_FORWARD_LEVELS=$Levels
$env:HOTR_FORWARD_GOAL_AWARE=if ($GoalAware) { '1' } else { '0' }
$env:TEMP="$output/Temp"
$env:TMP=$env:TEMP
$env:TMPDIR=$env:TEMP
$env:UPM_CACHE_ROOT='F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$exe='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$worker=Start-Process $exe -ArgumentList '-batchmode','-nographics','-projectPath',$project,
    '-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache','-logFile',"$output/Unity.log",
    '-executeMethod',$method -WindowStyle Hidden -PassThru
if ($ComboStudy -and !$worker.HasExited) { $worker.PriorityClass='BelowNormal' }
$worker.WaitForExit()
exit $worker.ExitCode
