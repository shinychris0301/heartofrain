param(
    [string]$Workspace = 'E:/HOTR_BuildTemp/ApprovedArtModel20261126',
    [string]$Output = $PSScriptRoot,
    [switch]$Before
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../../../../..").Path
$workspacePath = [IO.Path]::GetFullPath($Workspace)
if ($workspacePath -notlike 'E:\*' -or (Join-Path $workspacePath 'Unity') -eq (Join-Path $repo 'Unity')) {
    throw 'Use an isolated model project on E:.'
}
$editor = Join-Path $workspacePath 'Unity/Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editor | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/PlayerObstacleContacts.cs" -Destination $editor -Force
$method = if ($Before) { 'RunBefore' } else { 'Run' }
& "$repo/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Output $Output -Workspace $Workspace -Method "HeartOfTheRain.Verification.PlayerObstacleContacts.$method" -LogName 'NativeContacts.log'
exit $LASTEXITCODE
