param([string]$Output = $PSScriptRoot, [string]$Workspace = 'E:/HOTR_BuildTemp/LateChapterReferenceModel')
$ErrorActionPreference = 'Stop'
$workspacePath = [IO.Path]::GetFullPath($Workspace)
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
if ($workspacePath -notlike 'E:\*' -or (Join-Path $workspacePath 'Unity') -eq (Join-Path $root 'Unity')) {
    throw 'Use an isolated E: model project.'
}
$editor = Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editor | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/ApprovedModelReview.cs" -Destination $editor -Force
& "$root/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Workspace $Workspace -Output $Output -Method 'HeartOfTheRain.Verification.ApprovedModelReview.Run' -LogName 'ApprovedNativeModel.log'
exit $LASTEXITCODE
