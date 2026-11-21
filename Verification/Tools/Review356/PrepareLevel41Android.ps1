$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review356\Level41Preflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL41_PREFLIGHT' -or @($report.path).Count -ne 10 -or $report.bestEggs -ne 0 -or $report.bestVacant -ne 0){throw 'Level 41 candidate route has not passed'}
if(-not(Test-Path -LiteralPath $target)){throw 'E: isolated Unity clone missing'}
foreach($relative in @(
    'M46\Runtime\BoardPresentation.cs',
    'M48\Runtime\CampaignValidationPure.cs',
    'M48\M48Chapter01Boards.asset',
    'M48\M48GameplayUIAssets.asset',
    'M47\GameplayUIAssets.asset',
    'M47\Runtime\GameplayHUD.cs',
    'M47\Runtime\GoalIconLayout106.cs',
    'App\PreLevel\Runtime\ObstacleIntroductionRules.cs'
)){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level41_Egg356.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L041.json') -Force
$artSource=Join-Path $source 'Gameplay\Art\Review356'
$artTarget=Join-Path $target 'Gameplay\Art\Review356'
New-Item -ItemType Directory -Path $artTarget -Force|Out-Null
Copy-Item -LiteralPath $artSource -Destination (Split-Path $artTarget -Parent) -Recurse -Force
Copy-Item -LiteralPath ($artSource+'.meta') -Destination ($artTarget+'.meta') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review356\Level41DeviceHarness356.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
if(-not $template.Contains('// PATH_FROM_MODEL_REPORT')){throw 'Harness path marker missing'}
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level41DeviceHarness356.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$oldGuid='9754a6ee1b8d4165b9cce1f22e355040';$newGuid='9754a6ee1b8d4165b9cce1f22e356041'
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level40DeviceHarness355.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Level 40 harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Level 40 scene binding missing'}
$sceneText=$sceneText.Replace($oldGuid,$newGuid).Replace('Level40DeviceHarness355','Level41DeviceHarness356')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration355') -or -not $build.Contains('HOTR_REVIEW355_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration355','integration356').Replace('HOTR_REVIEW355_','HOTR_REVIEW356_').Replace('0.9.181-level40-preview','0.9.182-level41-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration355')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration355','integration356').Replace('HOTR_REVIEW355_BUILD','HOTR_REVIEW356_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 41 Android preview'
