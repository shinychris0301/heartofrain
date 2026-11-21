$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review354\Level39Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL39_CANDIDATE' -or @($report.path).Count -ne 9 -or $report.terminalMoves -ne 16 -or $report.terminalVacant -ne 0){throw 'Level 39 candidate route has not passed'}
if(-not(Test-Path -LiteralPath $target)){throw 'Existing E: isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs','M48\Runtime\AdvancedObstaclePresentationPure.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level39_SpiritPillarSoil354.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L039.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review354\Level39DeviceHarness354.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
if(-not $template.Contains('// PATH_FROM_MODEL_REPORT')){throw 'Harness path marker missing'}
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level39DeviceHarness354.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$oldGuid='9754a6ee1b8d4165b9cce1f22e353038';$newGuid='9754a6ee1b8d4165b9cce1f22e354039'
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level38DeviceHarness353.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Level 38 harness meta differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Level 38 scene binding missing'}
$sceneText=$sceneText.Replace($oldGuid,$newGuid).Replace('Level38DeviceHarness353','Level39DeviceHarness354')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration353') -or -not $build.Contains('HOTR_REVIEW353_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration353','integration354').Replace('HOTR_REVIEW353_','HOTR_REVIEW354_').Replace('0.9.179-level38-preview','0.9.180-level39-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration353')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration353','integration354').Replace('HOTR_REVIEW353_BUILD','HOTR_REVIEW354_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 39 Android preview'
