param(
    [string]$Output = 'E:/HOTR_BuildTemp/Chapter2PlayerStudy',
    [string]$Workspace = 'E:/HOTR_BuildTemp/LateChapterReferenceModel'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$workspacePath = [IO.Path]::GetFullPath($Workspace)
if ($workspacePath -notlike 'E:\*' -or (Join-Path $workspacePath 'Unity') -eq (Join-Path $root 'Unity')) {
    throw 'Use an isolated E: model workspace.'
}
$editor = Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editor | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/VisibleBoardStudy.cs" -Destination $editor -Force
& "$root/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Output $Output -Workspace $Workspace -Method 'HeartOfTheRain.Verification.VisibleBoardStudy.Run' -LogName VisibleBoardStudy.log
exit $LASTEXITCODE
