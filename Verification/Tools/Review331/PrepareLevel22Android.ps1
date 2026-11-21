$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated Review331 clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
foreach($relative in @(
    'M46\Runtime\BoardModel.cs','M46\Runtime\BoardContinuation.cs',
    'Boosters\Runtime\BoosterRulesPure.cs','M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\CampaignValidationPure.cs','M47\Runtime\GameplayScreen.cs',
    'App\PreLevel\Runtime\HomeLevelFlow.cs','M48\M48Chapter01Boards.asset'
)){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level22_CrateCabinets331.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L022.json') -Force
$review=Join-Path $target 'Verification\Review264'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level22DeviceHarness331.cs.txt') -Destination (Join-Path $review 'Level22DeviceHarness331.cs') -Force
@('fileFormatVersion: 2','guid: 9754a6ee1b8d4165b9cce1f22e331024','MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}','  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath (Join-Path $review 'Level22DeviceHarness331.cs.meta') -Encoding UTF8
$utf8=[Text.UTF8Encoding]::new($false)
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('95166bcb40314b38ac742b58f2e10330')){throw 'Level 21 harness binding missing'}
$sceneText=$sceneText.Replace('95166bcb40314b38ac742b58f2e10330','9754a6ee1b8d4165b9cce1f22e331024').Replace('Level21DeviceHarness330','Level22DeviceHarness331')
[IO.File]::WriteAllText($scene,$sceneText,$utf8)
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration330') -or -not $build.Contains('HOTR_REVIEW330_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration330','integration331').Replace('HOTR_REVIEW330_','HOTR_REVIEW331_').Replace('Review330','Review331').Replace('0.9.160-level21-preview','0.9.161-level22-preview')
[IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration330')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration330','integration331').Replace('HOTR_REVIEW330_BUILD','HOTR_REVIEW331_BUILD')
    [IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output 'Prepared E: isolated Level 22 Android preview'
