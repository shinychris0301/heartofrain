param(
    [string]$Output,
    [string]$Workspace = 'E:/HOTR_BuildTemp/LateChapterReferenceModel',
    [ValidateSet(1,2)][int]$Chapter = 2,
    [switch]$Verify,
    [switch]$WaitForCompletion,
    [string]$Journal
)
$ErrorActionPreference = 'Stop'
$defaultOutput = if ($Chapter -eq 1) {'E:/HOTR_BuildTemp/PlayerReview001_100/Manual'} else {'E:/HOTR_BuildTemp/PlayerBoardReview051_100/ManualBoards'}
if (!$Output) {$Output = $defaultOutput}
if (!$Journal) {$Journal = $defaultOutput}
$root = (Resolve-Path "$PSScriptRoot/../../../../..").Path
$workspacePath = [IO.Path]::GetFullPath($Workspace)
if ($workspacePath -notlike 'E:\*' -or (Join-Path $workspacePath 'Unity') -eq (Join-Path $root 'Unity')) {
    throw 'Use an isolated E: model workspace.'
}
$editor = Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editor | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/ManualBoards.cs" -Destination $editor -Force
$env:HOTR_MANUAL_CHAPTER = "$Chapter"
if ($Chapter -eq 1) {
    $levelTarget=Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/M47/Data/Levels'
    New-Item -ItemType Directory -Force $levelTarget | Out-Null
    1..50 | ForEach-Object {
        $name='C01_L{0:D3}.json' -f $_
        Copy-Item -LiteralPath "$root/Unity/Assets/HeartOfTheRain/M47/Data/Levels/$name" -Destination $levelTarget -Force
    }
}
$method = 'HeartOfTheRain.Verification.ManualBoards.Run'
$logName = 'ManualBoards.log'
if ($Verify) {
    $method = 'HeartOfTheRain.Verification.ManualBoards.Verify'
    $logName = 'VerifyManualBoards.log'
    $env:HOTR_MANUAL_INPUT = (Resolve-Path -LiteralPath $Journal).Path
    $env:HOTR_MANUAL_WAIT = if ($WaitForCompletion) {'1'} else {'0'}
}
& "$root/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Output $Output -Workspace $Workspace -Method $method -LogName $logName
exit $LASTEXITCODE
