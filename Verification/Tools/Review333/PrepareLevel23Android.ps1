$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review333\Level23Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL23_CANDIDATE' -or @($report.path).Count -ne 18){throw 'Native Level 23 path has not passed'}
foreach($relative in @(
    'M46\Runtime\BoardModel.cs','M46\Runtime\BoardContinuation.cs',
    'Boosters\Runtime\BoosterRulesPure.cs','M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\CampaignValidationPure.cs','M47\Runtime\GameplayScreen.cs',
    'M47\Runtime\CoveredFloorVisual255.cs','M48\M48Chapter01Boards.asset'
)){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level23_VioletCabinetFloor333.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L023.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level23DeviceHarness333.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_NATIVE_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level23DeviceHarness333.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
@('fileFormatVersion: 2','guid: 9754a6ee1b8d4165b9cce1f22e333024','MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}','  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath ($harness+'.meta') -Encoding UTF8
$utf8=[Text.UTF8Encoding]::new($false)
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e331024')){throw 'Level 22 harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e331024','9754a6ee1b8d4165b9cce1f22e333024').Replace('Level22DeviceHarness331','Level23DeviceHarness333')
[IO.File]::WriteAllText($scene,$sceneText,$utf8)
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration331') -or -not $build.Contains('HOTR_REVIEW331_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration331','integration333').Replace('HOTR_REVIEW331_','HOTR_REVIEW333_').Replace('0.9.161-level22-preview','0.9.162-level23-preview')
[IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration331')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration331','integration333').Replace('HOTR_REVIEW331_BUILD','HOTR_REVIEW333_BUILD')
    [IO.File]::WriteAllText($file,$content,$utf8)
}
Write-Output 'Prepared E: isolated Level 23 Android preview'
