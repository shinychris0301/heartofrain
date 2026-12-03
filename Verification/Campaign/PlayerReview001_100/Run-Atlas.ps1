param([string]$Output='E:/HOTR_BuildTemp/PlayerReview001_100/AtlasAfter',
      [string]$Workspace='E:/HOTR_BuildTemp/LateChapterReferenceModel')
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/../../..").Path
$project=[IO.Path]::GetFullPath("$Workspace/Unity")
if(!$project.StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase) -or $project -eq "$repo\Unity"){
    throw 'Use an isolated Unity project on E:'
}
$editor=Join-Path $project 'Assets/HeartOfTheRain/Verification/Editor'
New-Item -ItemType Directory -Force $editor | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/FreeAtlasReview.cs" -Destination $editor -Force
& "$repo/Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1" -Workspace $Workspace -Output $Output -Method HeartOfTheRain.Verification.FreeAtlasReview.Run -LogName Atlas.log
exit $LASTEXITCODE
