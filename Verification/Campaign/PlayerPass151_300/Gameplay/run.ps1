param([string]$Levels='', [string]$RunName='Current',[string]$ProjectPath='',[switch]$TurtleWitness,[string]$WinWitness='',[string]$ReplayReceipts='')
$ErrorActionPreference='Stop'
if ($RunName -notmatch '^[A-Za-z0-9_-]+$') { throw 'Set a single run name.' }
$repo=(Resolve-Path "$PSScriptRoot/../../../..").Path
$project=if($ProjectPath){(Resolve-Path $ProjectPath).Path}else{Join-Path $repo 'Unity'}
$openProjects=Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    ($_.CommandLine.Replace('/','\') -match ('(?i)-projectPath\s+"?'+[regex]::Escape($project)+'(?:"|\s|$)'))
}
if($openProjects){throw 'The main Unity project is already open.'}
$output="F:/HOTR_BuildTemp/PlayerPass151_300/$RunName"
New-Item -ItemType Directory -Force "$output/Temp" | Out-Null
$env:TEMP="$output/Temp";$env:TMP=$env:TEMP;$env:TMPDIR=$env:TEMP
$env:UPM_CACHE_ROOT='F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT=$output
$env:HOTR_LIVE_PLAYER_PASS='1'
$env:HOTR_LIVE_PLAYER_LEVELS=$Levels
$env:HOTR_PLAYER_PASS_282_WITNESS=if($TurtleWitness){Join-Path $repo 'Verification/Campaign/PlayerPass151_300/Obstacles261/Level282.json'}else{''}
$env:HOTR_PLAYER_PASS_269_WITNESS=if($WinWitness){(Resolve-Path $WinWitness).Path}else{''}
$env:HOTR_PLAYER_PASS_RENDERED_RECEIPTS=$ReplayReceipts
$editor='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$inputs=[ordered]@{}
foreach($source in 'M46/Runtime/BoardModel.cs','M47/Runtime/GameplayScreen.cs','M48/Runtime/ChapterSixMummyRules.cs','M48/Runtime/AdvancedObstacleRulesPure.cs',
    'Verification/Editor/CampaignPlayerReview400.cs','Verification/Editor/PlayerPass151To300.cs','Verification/Editor/PlayerPassTurtleWitness.cs'){
    $inputs[$source]=(Get-FileHash -LiteralPath "$project/Assets/HeartOfTheRain/$source").Hash.ToLowerInvariant()
}
[IO.File]::WriteAllText("$output/SourceInputs.json",($inputs|ConvertTo-Json))
$arguments=@('-batchmode','-projectPath',$project,'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-logFile',"$output/Unity.log",'-executeMethod','HeartOfTheRain.Verification.ChapterTwoDraftVerification.PlayCurrentCampaign')
if($ReplayReceipts){
    $arguments[-1]='HeartOfTheRain.Verification.ChapterTwoDraftVerification.ValidateRenderedPlayerReceipts'
    $arguments+='-nographics','-quit'
}
$run=Start-Process $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
exit $run.ExitCode
