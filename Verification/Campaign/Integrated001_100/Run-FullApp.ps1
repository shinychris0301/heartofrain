param([string]$Output='E:/HOTR_BuildTemp/IntegratedCampaign361/UnityFull',[string]$LegacyChapterProfile,[string]$PreviousRun,[switch]$LoadingProbe,[switch]$CleanOpenings,[switch]$ChapterRewards)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../../..").Path
$project = Join-Path $repo 'Unity'
$output = [IO.Path]::GetFullPath($Output)
if(!$output.StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase)){throw 'Use E: for Unity verification outputs'}
$editorFolder = Join-Path $project 'Assets/HeartOfTheRain/Verification/Editor'
$sources = @("$PSScriptRoot/FullAppPlay.cs","$PSScriptRoot/../PlayerReview001_100/PlayerCampaignReview.cs")
$entry = 'RunIntegratedCampaign'
if($ChapterRewards){
    $sources=@("$PSScriptRoot/../ChapterCompletionReward/ChapterRewardChecks.cs","$PSScriptRoot/../PlayerReview001_100/PlayerCampaignReview.cs")
    $entry='RunChapterRewardChecks'
    $env:HOTR_CHAPTER_REWARD_CHECKS='1'
}
if($CleanOpenings){
    $sources=@("$PSScriptRoot/CleanOpenings.cs")
    $entry='RunCleanBoardCapture'
    $env:HOTR_CLEAN_OPENINGS='362'
}
if($LoadingProbe){
    $sources=@("$PSScriptRoot/LoadingProbe.cs")
    $entry='RunLoadingSeedProbe'
    $case=Get-Content "$PSScriptRoot/UpgradeChapterTwo/Stages/L055.json" -Raw | ConvertFrom-Json
    if($case.status -ne 'Won' -or $case.loadingRetries.Count -ne 1){throw 'The completed Android reproduction is required'}
    $env:HOTR_LOADING_CANCELLED_SEED=$case.loadingRetries[0].cancelledSeed
    $env:HOTR_LOADING_RETRY_SEED=$case.seed
    $env:HOTR_LOADING_SEED_PROBE='361'
}
$staged = @()
New-Item -ItemType Directory -Force $output,"$output/Temp","$output/GI" | Out-Null
try {
    foreach ($source in $sources) {
        $dest = Join-Path $editorFolder (Split-Path $source -Leaf)
        if ((Test-Path -LiteralPath $dest) -or (Test-Path -LiteralPath "$dest.meta")) { throw "Verification seam already exists at $dest" }
        Copy-Item -LiteralPath $source -Destination $dest
        $staged += @{path=$dest; hash=(Get-FileHash -LiteralPath $source).Hash}
    }
    $env:HOTR_FULL_CAMPAIGN='361'
    $env:HOTR_INTEGRATED_LEGACY_PROFILE=$LegacyChapterProfile
    $env:HOTR_INTEGRATED_PREVIOUS_RUN=$PreviousRun
    $env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT=$output
    $env:TEMP="$output/Temp"
    $env:TMP=$env:TEMP
    $editor='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
    $params=@('-batchmode','-force-d3d11','-projectPath',"`"$project`"",'-giCustomCacheLocation',"`"$output/GI`"",
        '-logFile',"`"$output/Unity.log`"",'-executeMethod',"HeartOfTheRain.Verification.ChapterTwoDraftVerification.$entry")
    $process=Start-Process -FilePath $editor -ArgumentList $params -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if($process.ExitCode -ne 0){throw "Unity exited $($process.ExitCode). See $output/Unity.log"}
} finally {
    foreach($item in $staged){
        if((Test-Path -LiteralPath $item.path) -and (Get-FileHash -LiteralPath $item.path).Hash -eq $item.hash){
            Remove-Item -LiteralPath $item.path
            if(Test-Path -LiteralPath "$($item.path).meta"){Remove-Item -LiteralPath "$($item.path).meta"}
        }
    }
}
