$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review349\Level35Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL35_VIOLET_LASER_CANDIDATE' -or @($report.path).Count -ne 17 -or $report.terminalMoves -ne 1){throw 'Level 35 candidate route has not passed'}
Copy-Item -LiteralPath (Join-Path $source 'M46\Runtime\BoardModel.cs') -Destination (Join-Path $target 'M46\Runtime\BoardModel.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'M46\Runtime\BoardPresentation.cs') -Destination (Join-Path $target 'M46\Runtime\BoardPresentation.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level35_VioletLaser349.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L035.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level35DeviceHarness349.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level35DeviceHarness349.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level34DeviceHarness348.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e348034','9754a6ee1b8d4165b9cce1f22e349035')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e348034')){throw 'Level 34 prior harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e348034','9754a6ee1b8d4165b9cce1f22e349035').Replace('Level34DeviceHarness348','Level35DeviceHarness349')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration348') -or -not $build.Contains('HOTR_REVIEW348_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration348','integration349').Replace('HOTR_REVIEW348_','HOTR_REVIEW349_').Replace('0.9.175-level34-preview','0.9.176-level35-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration348')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration348','integration349').Replace('HOTR_REVIEW348_BUILD','HOTR_REVIEW349_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 35 Android preview'
