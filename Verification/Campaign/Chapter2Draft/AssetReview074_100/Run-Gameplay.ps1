param(
    [string]$Output = $PSScriptRoot,
    [string]$Workspace = 'E:/HOTR_BuildTemp/LateChapterReferenceModel',
    [switch]$Focused,
    [switch]$AttemptSeeds,
    [switch]$RetiredRetry
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$workspacePath = [IO.Path]::GetFullPath($Workspace)
if ($workspacePath -notlike 'E:\*' -or (Join-Path $workspacePath 'Unity') -eq (Join-Path $root 'Unity')) {
    throw 'Use an isolated model project on E:.'
}
$editorSources = Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editorSources | Out-Null
$review = if ($Focused -or $AttemptSeeds -or $RetiredRetry) { 'GameplayContacts' } else { 'GameplayReview' }
$method = if ($RetiredRetry) { 'RunRetiredRetry' } elseif ($AttemptSeeds) { 'RunAttemptSeeds' } else { 'Run' }
Copy-Item -LiteralPath "$PSScriptRoot/$review.cs" -Destination $editorSources -Force
& "$root/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Output $Output -Workspace $Workspace -Method "HeartOfTheRain.Verification.$review.$method" -LogName "$review-$method.log"
exit $LASTEXITCODE
