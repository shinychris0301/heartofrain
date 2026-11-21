$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not(Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review341\Level29Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL29_CANDIDATE' -or @($report.path).Count -ne 16 -or $report.terminalMoves -ne 19){throw 'Level 29 candidate route has not passed'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs','M48\Runtime\CampaignValidationPure.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level29_CabinetBulbs341.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L029.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level29DeviceHarness341.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level29DeviceHarness341.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level28DeviceHarness340.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e340028','9754a6ee1b8d4165b9cce1f22e341029')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if($sceneText.Contains('9754a6ee1b8d4165b9cce1f22e340028')){
    $sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e340028','9754a6ee1b8d4165b9cce1f22e341029').Replace('Level28DeviceHarness340','Level29DeviceHarness341')
}elseif(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e341029')){throw 'Level 29 harness binding missing'}
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if($build.Contains('integration340') -and $build.Contains('HOTR_REVIEW340_APK')){
    $build=$build.Replace('integration340','integration341').Replace('HOTR_REVIEW340_','HOTR_REVIEW341_').Replace('0.9.168-level28-preview','0.9.169-level29-preview')
}elseif(-not $build.Contains('integration341') -or -not $build.Contains('HOTR_REVIEW341_APK')){throw 'Unexpected isolated build template'}
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if($content.Contains('integration340')){
        $content=$content.Replace('integration340','integration341').Replace('HOTR_REVIEW340_BUILD','HOTR_REVIEW341_BUILD')
    }elseif(-not $content.Contains('integration341')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 29 Android preview'
