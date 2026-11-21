$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review329\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated Review329 clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$changes=@(
 'M46\Runtime\BoardModel.cs',
 'M46\Runtime\BoardPresentation.cs',
 'M48\Runtime\AdvancedObstacleRulesPure.cs',
 'M48\Runtime\AdvancedObstaclePresentationPure.cs',
 'M48\Runtime\SafeCoinRules280.cs',
 'M47\Runtime\GameplayScreen.cs'
)
foreach($relative in $changes){
 $from=Join-Path $source $relative;$to=Join-Path $target $relative
 if(-not (Test-Path -LiteralPath $from)){throw "Source missing $relative"}
 Copy-Item -LiteralPath $from -Destination $to -Force
 if(Test-Path -LiteralPath ($from+'.meta')){Copy-Item -LiteralPath ($from+'.meta') -Destination ($to+'.meta') -Force}
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level20_ThreePhaseSafe329.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L020.json') -Force
$review=Join-Path $target 'Verification\Review264'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level20DeviceHarness329.cs.txt') -Destination (Join-Path $review 'Level20DeviceHarness329.cs') -Force
@('fileFormatVersion: 2','guid: 85da7dfdfb29433fbdaa3290a2333290','MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}','  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath (Join-Path $review 'Level20DeviceHarness329.cs.meta') -Encoding UTF8
$utf8=[System.Text.UTF8Encoding]::new($false)
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[System.IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('c2f6f25a304d47ce99671c33d86328bf')){throw 'Level 19 harness binding missing'}
$sceneText=$sceneText.Replace('c2f6f25a304d47ce99671c33d86328bf','85da7dfdfb29433fbdaa3290a2333290').Replace('Level19DeviceHarness328','Level20DeviceHarness329')
[System.IO.File]::WriteAllText($scene,$sceneText,$utf8)
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[System.IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration328') -or -not $build.Contains('HOTR_REVIEW328_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration328','integration329').Replace('HOTR_REVIEW328_','HOTR_REVIEW329_').Replace('Review328','Review329').Replace('0.9.158-level19-preview','0.9.159-level20-preview')
[System.IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
 $file=Join-Path $target $relative;$content=[System.IO.File]::ReadAllText($file)
 if(-not $content.Contains('integration328')){throw "Unexpected build guard $relative"}
 $content=$content.Replace('integration328','integration329').Replace('HOTR_REVIEW328_BUILD','HOTR_REVIEW329_BUILD')
 [System.IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output 'Prepared E: isolated Level 20 Android preview'
