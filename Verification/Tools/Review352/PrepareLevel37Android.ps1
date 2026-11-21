$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review352\Level37Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL37_CANDIDATE' -or @($report.path).Count -ne 8 -or $report.terminalMoves -ne 9){throw 'Level 37 candidate route has not passed'}
if(-not(Test-Path -LiteralPath $target)){throw 'Existing E: isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level37_VioletEmeraldCrate352.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L037.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level37DeviceHarness352.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level37DeviceHarness352.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level36DeviceHarness351.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e351036','9754a6ee1b8d4165b9cce1f22e352037')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e351036')){throw 'Level 36 prior harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e351036','9754a6ee1b8d4165b9cce1f22e352037').Replace('Level36DeviceHarness351','Level37DeviceHarness352')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration351') -or -not $build.Contains('HOTR_REVIEW351_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration351','integration352').Replace('HOTR_REVIEW351_','HOTR_REVIEW352_').Replace('0.9.177-level36-preview','0.9.178-level37-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration351')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration351','integration352').Replace('HOTR_REVIEW351_BUILD','HOTR_REVIEW352_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 37 Android preview'
