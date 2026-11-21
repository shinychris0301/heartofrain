$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not(Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review342\Level30Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL30_CANDIDATE' -or @($report.path).Count -ne 8 -or $report.terminalMoves -ne 22){throw 'Level 30 candidate route has not passed'}
foreach($relative in @(
    'M46\Runtime\BoardModel.cs','M46\Runtime\M46AtlasBank.cs','M46\Runtime\GameplayVisualR1.cs',
    'M47\Runtime\GameplayScreen.cs','M47\Runtime\GameplayHUD.cs','M47\Runtime\ActiveBoardVisual281.cs',
    'M48\Runtime\CampaignValidationPure.cs','M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\AdvancedObstaclePresentationPure.cs','M47\GameplayUIAssets.asset',
    'M48\M48GameplayUIAssets.asset','App\PreLevel\Runtime\ObstacleIntroductionRules.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level30_LaserCabinet342.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L030.json') -Force
$artSource=Join-Path $source 'Gameplay\Art\Review342'
$artTarget=Join-Path $target 'Gameplay\Art\Review342'
New-Item -ItemType Directory -Path $artTarget -Force|Out-Null
Copy-Item -LiteralPath $artSource -Destination (Split-Path -Parent $artTarget) -Recurse -Force
Copy-Item -LiteralPath ($artSource+'.meta') -Destination ($artTarget+'.meta') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level30DeviceHarness342.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level30DeviceHarness342.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level29DeviceHarness341.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e341029','9754a6ee1b8d4165b9cce1f22e342030')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if($sceneText.Contains('9754a6ee1b8d4165b9cce1f22e341029')){
    $sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e341029','9754a6ee1b8d4165b9cce1f22e342030').Replace('Level29DeviceHarness341','Level30DeviceHarness342')
}elseif(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e342030')){throw 'Level 30 harness binding missing'}
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if($build.Contains('integration341') -and $build.Contains('HOTR_REVIEW341_APK')){
    $build=$build.Replace('integration341','integration342').Replace('HOTR_REVIEW341_','HOTR_REVIEW342_').Replace('0.9.169-level29-preview','0.9.170-level30-preview')
}elseif(-not $build.Contains('integration342') -or -not $build.Contains('HOTR_REVIEW342_APK')){throw 'Unexpected isolated build template'}
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if($content.Contains('integration341')){
        $content=$content.Replace('integration341','integration342').Replace('HOTR_REVIEW341_BUILD','HOTR_REVIEW342_BUILD')
    }elseif(-not $content.Contains('integration342')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 30 Android preview'
