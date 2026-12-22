param([switch]$SamplePlayers)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$source = "$root/Unity"
$project = if ($SamplePlayers) { 'F:/HOTR_BuildTemp/Chapter6Campaign/ModelProject' } else { 'F:/HOTR_BuildTemp/Chapter6RouteStudy/Unity' }
$run = "F:/HOTR_BuildTemp/PlayerPass151_300/Checks-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmss'))"
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $_.CommandLine -and $_.CommandLine.Replace('\','/').Contains($project) }) {
    throw "Unity is already using $project"
}
New-Item -ItemType Directory -Force "$run/Temp","$project/Assets/Review/Editor","$project/Packages","$project/ProjectSettings" | Out-Null
& robocopy "$source/Assets" "$project/Assets" '*.cs' '*.cs.meta' '*.asmdef' '*.asmdef.meta' '*.asmref' '*.asmref.meta' '*.rsp' '*.dll' /S /XD 'StreamingAssets' /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Copying the Unity source failed ($LASTEXITCODE)." }
Copy-Item "$source/Packages/*.json" "$project/Packages/"
Copy-Item "$source/ProjectSettings/ProjectVersion.txt" "$project/ProjectSettings/"
foreach ($dir in 'M47/Data/Levels','Verification/Editor','App/PreLevel') {
    $files = switch ($dir) {
        'M47/Data/Levels' { 'C0[456]_L*.json*' }
        'Verification/Editor' { 'LegacyHeldBlooms231.json*'; 'SpringReservoirPrototype.json*' }
        'App/PreLevel' { 'PreLevelAssets.asset*' }
    }
    foreach ($filter in $files) { Copy-Item "$source/Assets/HeartOfTheRain/$dir/$filter" "$project/Assets/HeartOfTheRain/$dir/" }
}
$campaign = (Resolve-Path "$PSScriptRoot/../..").Path
Copy-Item "$campaign/Chapter4/PlayerReview/ChapterFourPlayerProbe.cs" "$project/Assets/Review/"
Copy-Item "$campaign/Levels151_250Playtest/ForwardAttempts.cs","$campaign/Levels151_250Playtest/AttemptSettlement.cs","$PSScriptRoot/ObstacleAndSettlementReview.cs" "$project/Assets/Review/Editor/"
Copy-Item "$campaign/Chapter6/PlayerReview/ChapterSixForwardPlayer.cs","$campaign/Chapter6/PlayerReview/AttemptSeedPlayerReview.cs","$campaign/Chapter6/PlayerReview/VisibleGoalStrategy.cs" "$project/Assets/Review/Editor/"
$env:HOTR_100_SETTLEMENT = "$run/Settlement"
$env:HOTR_PLAYTEST_SOURCE_ROOT = $root
$env:TEMP = "$run/Temp"
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$game = (Resolve-Path "$project/Assets/HeartOfTheRain").Path
$fingerprints = [ordered]@{}
Get-ChildItem "$game/M46/Runtime","$game/M47/Runtime","$game/M48/Runtime" -Filter '*.cs' | Sort-Object FullName | ForEach-Object {
    $fingerprints[$_.FullName.Substring($game.Length+1).Replace('\','/')] = (Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()
}
[IO.File]::WriteAllText("$run/BoardSources.json",($fingerprints | ConvertTo-Json))
$method = 'HeartOfTheRain.Verification.ObstacleAndSettlementReview.Run'
if ($SamplePlayers) {
    $method = 'HeartOfTheRain.Verification.AttemptSeedPlayerReview.RunChaptersFourToSix'
    $env:HOTR_ATTEMPT_REVIEW_OUTPUT = "$run/Samples"
    $env:HOTR_ATTEMPT_FOLLOWUP = '0'
    $env:HOTR_FORWARD_GOAL_AWARE = '1'
    $env:HOTR_FORWARD_LEVELS = ''
}
$argsList = @('-batchmode','-nographics','-quit','-projectPath',$project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-executeMethod',$method,'-logFile',"$run/Unity.log",
    '-hudGoalReceipts',"$campaign/Release408/Chapter5Android",'-hudGoalOutput',"$run/GoalFlights.json")
Write-Output $run
$process = Start-Process $editor -ArgumentList $argsList -PassThru -WindowStyle Hidden -Wait
exit $process.ExitCode
