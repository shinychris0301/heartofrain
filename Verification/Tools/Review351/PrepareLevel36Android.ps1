$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review351\Level36Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE' -or @($report.path).Count -ne 26 -or $report.terminalMoves -ne 4){throw 'Level 36 candidate route has not passed'}
if(-not(Test-Path -LiteralPath $target)){throw 'Existing E: isolated Unity clone missing'}
Copy-Item -LiteralPath (Join-Path $source 'M46\Runtime\BoardModel.cs') -Destination (Join-Path $target 'M46\Runtime\BoardModel.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'M47\Runtime\GameplayScreen.cs') -Destination (Join-Path $target 'M47\Runtime\GameplayScreen.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'M47\Runtime\CoveredFloorVisual255.cs') -Destination (Join-Path $target 'M47\Runtime\CoveredFloorVisual255.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level36_SpiritCabinetFloor351.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L036.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level36DeviceHarness351.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level36DeviceHarness351.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level35DeviceHarness349.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e349035','9754a6ee1b8d4165b9cce1f22e351036')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e349035')){throw 'Level 35 prior harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e349035','9754a6ee1b8d4165b9cce1f22e351036').Replace('Level35DeviceHarness349','Level36DeviceHarness351')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration349') -or -not $build.Contains('HOTR_REVIEW349_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration349','integration351').Replace('HOTR_REVIEW349_','HOTR_REVIEW351_').Replace('0.9.176-level35-preview','0.9.177-level36-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration349')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration349','integration351').Replace('HOTR_REVIEW349_BUILD','HOTR_REVIEW351_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 36 Android preview'
