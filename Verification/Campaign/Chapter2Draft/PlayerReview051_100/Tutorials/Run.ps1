param([ValidateSet("Before","After","Cards","Previews")][string]$Mode="After",[string]$Unity="C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe")
$ErrorActionPreference="Stop"
$repo=(Resolve-Path (Join-Path $PSScriptRoot "../../../../..")).Path
$project=Join-Path $repo "Unity"
if($Mode -eq "Before" -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot "Before.json"))){throw "The retained pre-fix report already exists. Use After on the current project."}
$work=Join-Path "E:/HOTR_BuildTemp" ("Chapter2Tutorials-"+$Mode+"-"+[Guid]::NewGuid().ToString("N"))
$temp=Join-Path $work "Temp"
$gi=Join-Path $work "Gi"
$log=Join-Path $work "Unity.log"
New-Item -ItemType Directory -Path $temp,$gi | Out-Null
$source=if($Mode -eq "Cards"){"PlayerTutorialCapture.cs"}elseif($Mode -eq "Previews"){"PlayerStartingPreview.cs"}else{"StartingBoosterAudit.cs"}
$helper=Join-Path $PSScriptRoot $source
$stage=Join-Path $project ("Assets/HeartOfTheRain/Verification/Editor/"+$source)
if((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath "$stage.meta")){throw "Helper already staged at $stage"}
Copy-Item -LiteralPath $helper -Destination $stage
try {
  $method=if($Mode -eq "Cards"){"CapturePlayerTutorials"}elseif($Mode -eq "Previews"){"CapturePlayerStartingPreview"}else{"AuditPlayerStartingPowers"}
  $modeArgs=if($Mode -in "Cards","Previews"){"-force-d3d11"}else{"-nographics -quit"}
  $launch=[Diagnostics.ProcessStartInfo]::new()
  $launch.FileName=$Unity
  $launch.Arguments="-batchmode $modeArgs -projectPath `"$project`" -executeMethod HeartOfTheRain.Verification.ChapterTwoDraftVerification.$method -logFile `"$log`" -giCustomCacheLocation `"$gi`""
  $launch.UseShellExecute=$false
  $launch.CreateNoWindow=$true
  $launch.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
  $launch.EnvironmentVariables["HOTR_START_TEST_MODE"]=$Mode
  $launch.EnvironmentVariables["HOTR_CHAPTER_TWO_CAPTURE_OUTPUT"]=$PSScriptRoot
  $launch.EnvironmentVariables["TEMP"]=$temp
  $launch.EnvironmentVariables["TMP"]=$temp
  $process=[Diagnostics.Process]::Start($launch)
  $process.WaitForExit()
  if($process.ExitCode -ne 0){throw "Unity exit $($process.ExitCode) see $log"}
} finally {
  if((Test-Path -LiteralPath $stage) -and ((Get-FileHash -LiteralPath $stage).Hash -eq (Get-FileHash -LiteralPath $helper).Hash)){
    Remove-Item -LiteralPath $stage
    if(Test-Path -LiteralPath "$stage.meta"){Remove-Item -LiteralPath "$stage.meta"}
  }
}
Write-Output "Unity $Mode completed. Full log at $log"
