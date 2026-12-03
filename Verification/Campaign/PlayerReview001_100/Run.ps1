param([string]$Output,[switch]$NaturalLoss)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/../../..").Path
$project=Join-Path $repo 'Unity'
$mode=if($NaturalLoss){'natural'}else{'retry'}
$work="E:/HOTR_BuildTemp/PlayerReview001_100/$mode"
if(!$Output){$Output=$work}
if(!([IO.Path]::GetFullPath($Output).StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase))){throw 'Capture output must be on E:'}
New-Item -ItemType Directory -Force $Output,"$work/Temp","$work/GI" | Out-Null
$source=Join-Path $PSScriptRoot 'PlayerCampaignReview.cs'
$stage=Join-Path $project 'Assets/HeartOfTheRain/Verification/Editor/PlayerCampaignReview.cs'
if((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath "$stage.meta")){throw "Verification helper already present at $stage"}
Copy-Item -LiteralPath $source -Destination $stage
try {
    $env:HOTR_CAMPAIGN_REVIEW=$mode
    $env:HOTR_CAMPAIGN_JOURNAL="$PSScriptRoot/ManualResults.json"
    $env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT=[IO.Path]::GetFullPath($Output)
    $env:TEMP="$work/Temp"
    $env:TMP=$env:TEMP
    $method='RunCampaignRetries'
    $process=Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe' -ArgumentList @('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $project),'-giCustomCacheLocation',('"{0}/GI"' -f $work),'-logFile',('"{0}/Unity.log"' -f $work),'-executeMethod',"HeartOfTheRain.Verification.ChapterTwoDraftVerification.$method") -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if($process.ExitCode -ne 0){throw "Unity exited $($process.ExitCode). See $work/Unity.log"}
} finally {
    if((Test-Path -LiteralPath $stage) -and ((Get-FileHash $stage).Hash -eq (Get-FileHash $source).Hash)){
        Remove-Item -LiteralPath $stage
        if(Test-Path -LiteralPath "$stage.meta"){Remove-Item -LiteralPath "$stage.meta"}
    }
}
