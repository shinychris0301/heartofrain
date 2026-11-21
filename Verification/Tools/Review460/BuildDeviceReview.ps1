param([switch]$Resume,[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='',[ValidateSet('com.heartoftherain.review460','com.heartoftherain.review460fresh')][string]$Package='com.heartoftherain.review460')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$work='E:\HOTR_BuildTemp\Review460'
$project='E:\HOTR_BuildTemp\GoldenHeartFullQA371\Game'
$evidence=Join-Path $root 'Verification\Evidence\GoldenHeart\Review460'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $project 'Assets\HeartOfTheRain'
$backup=Join-Path $work 'CloneBackup'
if(Test-Path -LiteralPath (Join-Path $backup 'Receipt.json')){
 if(-not $Resume){throw 'QA clone backup already exists; inspect prior run before retrying'}
 $priorReceipts=Get-Content -LiteralPath (Join-Path $backup 'Receipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 foreach($receipt in $priorReceipts){
  if((Get-FileHash -LiteralPath (Join-Path $project $receipt.path)).Hash -ne $receipt.sha256){throw ('Resume requires restored clone: '+$receipt.path)}
 }
}
$buildFolder=Join-Path $evidence ('Build'+$BuildSuffix)
New-Item -ItemType Directory -Force -Path $work,$backup,(Join-Path $work 'Temp'),(Join-Path $work 'GiCache'),$buildFolder|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache'
$env:ANDROID_HOME='E:\AndroidDev\Sdk';$env:HOTR_REVIEW460_BUILD='1'
$env:HOTR_REVIEW460_PACKAGE=$Package
$env:HOTR_BUILD_CHANNEL=$null
$env:HOTR_REVIEW460_BUILD_OUT=$buildFolder;$env:HOTR_REVIEW460_APK=Join-Path $work ('GoldenHeart_GameplayReview460'+$BuildSuffix+'.apk')
$utf8=[Text.UTF8Encoding]::new($false)
$review=Join-Path $target 'Verification\Review460'
New-Item -ItemType Directory -Force -Path $review,(Join-Path $review 'Editor')|Out-Null
$checks=Get-Content -LiteralPath (Join-Path (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402') 'FourTileChecks.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($checks.status -ne 'PASS_FOUR_TILES402' -or $checks.levels -ne 50 -or $checks.trialFaults -ne 0){throw 'Native palette checks must pass first'}
$qualified=Get-Content -LiteralPath (Join-Path $evidence 'NativeChecks.json') -Raw|ConvertFrom-Json
if($qualified.status -ne 'PASS_LEVEL47_NATIVE460' -or $qualified.engineErrors -ne 0){throw 'Native Level 47 qualification must pass'}
$trial=Get-Content -LiteralPath (Join-Path $evidence 'CheckedRoute.json') -Raw|ConvertFrom-Json
$level=Get-Content -LiteralPath (Join-Path $source 'M47\Data\Levels\C01_L047.json') -Raw|ConvertFrom-Json
$routes=@([pscustomobject]@{level=47;seed=$level.tileSeed;actions=@($trial.path);movesLeft=$qualified.routeMovesLeft;openingMoves=$level.movesProposal;firstCrates=$qualified.firstCrates;firstGhosts=$qualified.firstGhosts;firstFloor=$qualified.firstFloor})
[IO.File]::WriteAllText((Join-Path $review 'CheckedRoutes460.json'),([pscustomobject]@{levels=$routes}|ConvertTo-Json -Depth 10),$utf8)

foreach($relative in @('M46\Runtime','M48\Runtime','Boosters\Runtime','Resources\HOTR_LegacyLevels402','Gameplay\Art\Review401','Gameplay\Art\Review407','Gameplay\Art\Review413','Resources\HOTR_LegacyLevels409','Resources\HOTR_LegacyLevels410','Resources\HOTR_LegacyLevels411','Resources\HOTR_LegacyLevels414','Resources\HOTR_LegacyLevels415','Resources\HOTR_LegacyLevels416','Gameplay\Art\Review416','Resources\HOTR_LegacyLevels417','Gameplay\Art\Review417','Resources\HOTR_LegacyLevels418','Resources\HOTR_LegacyLevels419','Resources\HOTR_LegacyLevels421','Resources\HOTR_LegacyLevels422','Resources\HOTR_LegacyLevels423','Resources\HOTR_LegacyLevels424','Resources\HOTR_LegacyLevels427','Resources\HOTR_LegacyLevels428','Resources\HOTR_LegacyLevels430','Resources\HOTR_LegacyLevels431','Resources\HOTR_LegacyLevels432','Resources\HOTR_LegacyLevels433','Resources\HOTR_LegacyLevels434','Resources\HOTR_LegacyLevels435','Resources\HOTR_LegacyLevels437','Resources\HOTR_LegacyLevels438','Resources\HOTR_LegacyLevels439','Resources\HOTR_LegacyLevels440','Resources\HOTR_LegacyLevels441','Resources\HOTR_LegacyLevels442','Resources\HOTR_LegacyLevels443','Resources\HOTR_LegacyLevels444','Resources\HOTR_LegacyLevels445','Resources\HOTR_LegacyLevels446','Resources\HOTR_LegacyLevels447','Resources\HOTR_LegacyLevels448','Resources\HOTR_LegacyLevels449','Resources\HOTR_LegacyLevels450','Resources\HOTR_LegacyLevels451','Resources\HOTR_LegacyLevels452','Resources\HOTR_LegacyLevels453','Resources\HOTR_LegacyLevels454','Resources\HOTR_LegacyLevels455','Resources\HOTR_LegacyLevels456','Resources\HOTR_LegacyLevels457','Resources\HOTR_LegacyLevels458','Resources\HOTR_LegacyLevels459','Resources\HOTR_LegacyLevels460','Gameplay\Art\Review447','Gameplay\Art\Review442','Gameplay\Art\Review443','Gameplay\Art\Review343','Gameplay\Art\Review419','Gameplay\Art\Review431')){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Split-Path (Join-Path $target $relative)) -Recurse -Force}
foreach($relative in @('M48\M48Chapter01Boards.asset','App\Profile\Runtime\VersionedLevel117.cs','App\ServerGameplay\Runtime\HomeServerLevelFlow.cs','App\PreLevel\Runtime\ContinueLevelFlow.cs','App\PreLevel\Runtime\HomeLevelFlow.cs','M48\Resources\HOTR_Playtests\Campaign_Replays.json')){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force}
Copy-Item -LiteralPath (Join-Path $source 'M47\Data\Levels') -Destination (Join-Path $target 'M47\Data') -Recurse -Force
foreach($relative in @('App\PreLevel\Runtime\ObstacleIntroductionRules.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs','M47\Runtime\GameplayHUD.cs','M47\Runtime\EmeraldSleeveGeometry419.cs','M47\Runtime\EmeraldSleeveGeometry419.cs.meta','M47\Runtime\OpeningRamGuide424.cs','M47\Runtime\OpeningRamGuide424.cs.meta','M47\Runtime\OpeningRamTutorialGraphics425.cs','M47\Runtime\OpeningRamTutorialGraphics425.cs.meta','M47\Runtime\OpeningHammerGuide418.cs','M47\Runtime\OpeningHammerGuide418.cs.meta','M47\Runtime\EmeraldColumnVisual417.cs','M47\Runtime\EmeraldColumnVisual417.cs.meta','M47\Runtime\SafeCounter280.cs','M47\Runtime\SafePresentation416.cs','M47\Runtime\SafePresentation416.cs.meta','M47\Runtime\SafeLockHUD416.cs','M47\Runtime\SafeLockHUD416.cs.meta','M47\Runtime\ConnectedGrassBed413.cs','M47\Runtime\ConnectedGrassBed413.cs.meta','M47\Runtime\CoveredFloorVisual255.cs','M47\Runtime\ConnectedFloorSurface407.cs','M47\Runtime\ConnectedFloorSurface407.cs.meta','M47\Runtime\PlaybackPreparationJob79.cs','Verification\Editor\ObstacleIntroduction98Verification.cs','Verification\Editor\SleeveArt419Import.cs')){
 Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
foreach($relative in @('M47\Runtime\ConnectedSoil443.cs','M47\Runtime\ConnectedSoil443.cs.meta','M47\Runtime\LaserOpeningGuide442.cs','M47\Runtime\LaserOpeningGuide442.cs.meta','M47\Runtime\OpeningAxeGuide432.cs','M47\Runtime\OpeningAxeGuide432.cs.meta','M47\Runtime\OpeningAtlasGuide441.cs','M47\Runtime\OpeningAtlasGuide441.cs.meta')){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FourTileDeviceReview460.cs') -Destination (Join-Path $review 'FourTileDeviceReview460.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'CampaignDeviceBuild460.cs') -Destination (Join-Path $review 'Editor\CampaignDeviceBuild460.cs') -Force
$changes=@('ProjectSettings\ProjectSettings.asset','ProjectSettings\EditorBuildSettings.asset',
 'Assets\csc.rsp',
 'Assets\HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs',
 'Assets\HeartOfTheRain\App\ServerGameplay\Editor\StagingServerBuild104.cs',
 'Assets\HeartOfTheRain\App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')
$receipts=@()
foreach($relative in $changes){$path=Join-Path $project $relative;$saved=Join-Path $backup $relative;New-Item -ItemType Directory -Force -Path (Split-Path $saved)|Out-Null;Copy-Item -LiteralPath $path -Destination $saved;$receipts+=[pscustomobject]@{path=$relative;sha256=(Get-FileHash -LiteralPath $path).Hash}}
$receipts|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $backup 'Receipt.json') -Encoding UTF8
try {
 [IO.File]::WriteAllText((Join-Path $project 'Assets\csc.rsp'),'-define:HOTR_INTERNAL_LEVEL_PREVIEW264'+"`n",$utf8)
 foreach($relative in $changes|Where-Object {$_ -like '*.cs'}){
  $path=Join-Path $project $relative;$text=[IO.File]::ReadAllText($path)
  $selected=$relative.EndsWith('SdkCheckoutBuild125.cs')
  $anchor=if($selected){'public static bool GuardIfSelected(BuildReport report){'}else{'internal static void Guard(BuildReport report){'}
  if(-not $text.Contains($anchor)){throw ('Exact QA guard insertion point missing: '+$relative)}
  $branch=if($selected){'return true;'}else{'return;'}
  [IO.File]::WriteAllText($path,$text.Replace($anchor,$anchor+"`n            if(HeartOfTheRain.Verification.CampaignDeviceBuild460.IsReviewBuild(report))"+$branch),$utf8)
 }
 $key=Join-Path $work 'review460-debug.keystore'
 $jdk='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK'
 if(-not(Test-Path -LiteralPath $key)){
  $keyArguments='-J-Duser.home=E:\HOTR_BuildTemp\Review460 -J-Djava.io.tmpdir=E:\HOTR_BuildTemp\Review460\Temp -genkeypair -keystore "'+$key+'" -storepass android -keypass android -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 1000 -dname "CN=Android Debug,O=Android,C=US"'
  $keyProcess=Start-Process -FilePath (Join-Path $jdk 'bin\keytool.exe') -ArgumentList $keyArguments -Wait -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $work 'DebugKey.stdout.txt') -RedirectStandardError (Join-Path $work 'DebugKey.stderr.txt')
  if($keyProcess.ExitCode -ne 0){throw 'E: QA debug certificate creation failed'}
 }
 $engine='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
 foreach($phase in @('Prepare','Build')){
  $log=Join-Path $buildFolder ($phase+'.log')
  $unityArguments='-batchmode -nographics -quit -buildTarget Android -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -projectPath "'+$project+'" -executeMethod HeartOfTheRain.Verification.CampaignDeviceBuild460.'+$phase+' -logFile "'+$log+'"'
  $process=Start-Process -FilePath $engine -ArgumentList $unityArguments -Wait -PassThru -WindowStyle Hidden
  if($process.ExitCode -ne 0){throw ('QA '+$phase+' failed; see '+$log)}
 }
 $result=Get-Content -LiteralPath (Join-Path $buildFolder 'BuildReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($result.status -ne 'PASS_ISOLATED_REVIEW460'){throw ('QA build did not pass: '+$result.error)}
 'PASS_ISOLATED_REVIEW460: '+$env:HOTR_REVIEW460_APK
} finally {
 foreach($receipt in $receipts){$path=Join-Path $project $receipt.path;Copy-Item -LiteralPath (Join-Path $backup $receipt.path) -Destination $path -Force;if((Get-FileHash -LiteralPath $path).Hash -ne $receipt.sha256){throw ('QA clone restoration mismatch: '+$receipt.path)}}
 'Restored clone build settings and production build guards to their original hashes.'
}
