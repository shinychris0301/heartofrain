$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review330\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated Review330 clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level21_LanternCabinets330.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L021.json') -Force
$review=Join-Path $target 'Verification\Review264'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level21DeviceHarness330.cs.txt') -Destination (Join-Path $review 'Level21DeviceHarness330.cs') -Force
@('fileFormatVersion: 2','guid: 95166bcb40314b38ac742b58f2e10330','MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}','  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath (Join-Path $review 'Level21DeviceHarness330.cs.meta') -Encoding UTF8
$utf8=[Text.UTF8Encoding]::new($false)
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('85da7dfdfb29433fbdaa3290a2333290')){throw 'Level 20 harness binding missing'}
$sceneText=$sceneText.Replace('85da7dfdfb29433fbdaa3290a2333290','95166bcb40314b38ac742b58f2e10330').Replace('Level20DeviceHarness329','Level21DeviceHarness330')
[IO.File]::WriteAllText($scene,$sceneText,$utf8)
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration329') -or -not $build.Contains('HOTR_REVIEW329_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration329','integration330').Replace('HOTR_REVIEW329_','HOTR_REVIEW330_').Replace('Review329','Review330').Replace('0.9.159-level20-preview','0.9.160-level21-preview')
[IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration329')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration329','integration330').Replace('HOTR_REVIEW329_BUILD','HOTR_REVIEW330_BUILD')
    [IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output 'Prepared E: isolated Level 21 Android preview'
