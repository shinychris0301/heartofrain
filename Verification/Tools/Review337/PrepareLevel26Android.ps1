$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review337\Level26Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL26_CANDIDATE' -or @($report.path).Count -ne 18){throw 'Level 26 candidate route has not passed'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\AdvancedObstaclePresentationPure.cs','M47\Runtime\CoveredFloorVisual255.cs',
    'M48\M48Chapter01Boards.asset')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level26_RocketEmerald337.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L026.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level26DeviceHarness337.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_NATIVE_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level26DeviceHarness337.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
@('fileFormatVersion: 2','guid: 9754a6ee1b8d4165b9cce1f22e337026','MonoImporter:','  externalObjects: {}',
  '  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}',
  '  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath ($harness+'.meta') -Encoding UTF8
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e335025')){throw 'Level 25 harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e335025','9754a6ee1b8d4165b9cce1f22e337026').Replace('Level25DeviceHarness335','Level26DeviceHarness337')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration335') -or -not $build.Contains('HOTR_REVIEW335_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration335','integration337').Replace('HOTR_REVIEW335_','HOTR_REVIEW337_').Replace('0.9.164-level25-preview','0.9.166-level26-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration335')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration335','integration337').Replace('HOTR_REVIEW335_BUILD','HOTR_REVIEW337_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 26 Android preview'
