$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review348\Level34Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE' -or @($report.path).Count -ne 12 -or $report.terminalMoves -ne 14){throw 'Level 34 candidate route has not passed'}
Copy-Item -LiteralPath (Join-Path $source 'M46\Runtime\BoardModel.cs') -Destination (Join-Path $target 'M46\Runtime\BoardModel.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level34_CrateCabinetSoil348.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L034.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level34DeviceHarness348.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level34DeviceHarness348.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level33DeviceHarness347.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e347033','9754a6ee1b8d4165b9cce1f22e348034')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e347033')){throw 'Level 33 prior harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e347033','9754a6ee1b8d4165b9cce1f22e348034').Replace('Level33DeviceHarness347','Level34DeviceHarness348')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration347') -or -not $build.Contains('HOTR_REVIEW347_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration347','integration348').Replace('HOTR_REVIEW347_','HOTR_REVIEW348_').Replace('0.9.174-level33-soil-preview','0.9.175-level34-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration347')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration347','integration348').Replace('HOTR_REVIEW347_BUILD','HOTR_REVIEW348_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 34 Android preview'
