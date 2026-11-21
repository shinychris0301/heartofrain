$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review328\Unity6'
if(-not (Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated Review328 clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$changes=@(
 'M48\Runtime\AdvancedObstacleRulesPure.cs',
 'M48\Runtime\AdvancedObstaclePresentationPure.cs',
 'M47\Runtime\ActiveBoardVisual281.cs',
 'M47\Runtime\GameplayScreen.cs'
)
foreach($relative in $changes){
 $from=Join-Path $source $relative;$to=Join-Path $target $relative
 Copy-Item -LiteralPath $from -Destination $to -Force
 if(Test-Path -LiteralPath ($from+'.meta')){Copy-Item -LiteralPath ($from+'.meta') -Destination ($to+'.meta') -Force}
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level19_GhostEmerald327.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L019.json') -Force
$utf8=[System.Text.UTF8Encoding]::new($false)
$screen=Join-Path $target 'M47\Runtime\GameplayScreen.cs'
$text=[System.IO.File]::ReadAllText($screen)
$needle='levelIndex==17&&board.Level.columns==9&&board.Level.rows==11&&'
if(-not $text.Contains($needle)){throw 'Expected Level 18 visual binding missing'}
$text=$text.Replace('board.Level.activeCells.Length==75&&board.Level.obstacles.Count(o=>o.family=="ghostbox")==20)&&oldGraphics==null;',
 'board.Level.activeCells.Length==75&&board.Level.obstacles.Count(o=>o.family=="ghostbox")==20||'+"`r`n"+
 '                levelIndex==18&&board.Level.columns==9&&board.Level.rows==11&&'+"`r`n"+
 '                board.Level.activeCells.Length==95&&board.Level.obstacles.Count(o=>o.family=="ghostbox")==33)&&oldGraphics==null;')
if(-not $text.Contains('levelIndex==18&&board.Level.columns==9')){throw 'Level 19 board visual was not bound'}
[System.IO.File]::WriteAllText($screen,$text,$utf8)
$review=Join-Path $target 'Verification\Review264'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Level19DeviceHarness328.cs.txt') -Destination (Join-Path $review 'Level19DeviceHarness328.cs') -Force
@('fileFormatVersion: 2','guid: c2f6f25a304d47ce99671c33d86328bf','MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}','  userData: ','  assetBundleName: ','  assetBundleVariant: ') | Set-Content -LiteralPath (Join-Path $review 'Level19DeviceHarness328.cs.meta') -Encoding UTF8
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[System.IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('70b0350302de4e9685152d03273a48a3') -and -not $sceneText.Contains('c2f6f25a304d47ce99671c33d86328bf')){throw 'Expected harness binding missing'}
$sceneText=$sceneText.Replace('70b0350302de4e9685152d03273a48a3','c2f6f25a304d47ce99671c33d86328bf').Replace('Level18DeviceHarness326','Level19DeviceHarness328')
[System.IO.File]::WriteAllText($scene,$sceneText,$utf8)
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs'
$build=[System.IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('com.heartoftherain.integration324') -or -not $build.Contains('Review323')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration324','integration328').Replace('HOTR_REVIEW324_','HOTR_REVIEW328_').Replace('Review323','Review328').Replace('0.9.157-obstacle-preview','0.9.158-level19-preview')
[System.IO.File]::WriteAllText($buildFile,$build,$utf8)
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
 $file=Join-Path $target $relative;$content=[System.IO.File]::ReadAllText($file)
 if(-not $content.Contains('integration324')){throw "Unexpected build guard $relative"}
 $content=$content.Replace('integration324','integration328').Replace('HOTR_REVIEW324_BUILD','HOTR_REVIEW328_BUILD')
 [System.IO.File]::WriteAllText($file,$content,$utf8)
}
'Prepared E: isolated Level 19 Android preview'
