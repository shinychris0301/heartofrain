param([switch]$Resume,[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='',[ValidateSet('com.heartoftherain.review401','com.heartoftherain.review401fresh')][string]$Package='com.heartoftherain.review401')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$work='E:\HOTR_BuildTemp\Review401'
$project='E:\HOTR_BuildTemp\GoldenHeartFullQA371\Game'
$evidence=Join-Path $root 'Verification\Evidence\GoldenHeart\Review401'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $project 'Assets\HeartOfTheRain'
$backup=Join-Path $work 'CloneBackup'
if(Test-Path -LiteralPath $backup){
 if(-not $Resume){throw 'QA clone backup already exists; inspect prior run before retrying'}
 $priorReceipts=Get-Content -LiteralPath (Join-Path $backup 'Receipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 foreach($receipt in $priorReceipts){
  if((Get-FileHash -LiteralPath (Join-Path $project $receipt.path)).Hash -ne $receipt.sha256){throw ('Resume requires restored clone: '+$receipt.path)}
 }
}
$buildFolder=Join-Path $evidence ('Build'+$BuildSuffix)
New-Item -ItemType Directory -Force -Path $work,$backup,(Join-Path $work 'Temp'),(Join-Path $work 'GiCache'),$buildFolder|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:GRADLE_USER_HOME='E:\HOTR_FontGradleCache'
$env:ANDROID_HOME='E:\AndroidDev\Sdk';$env:HOTR_REVIEW401_BUILD='1'
$env:HOTR_REVIEW401_PACKAGE=$Package
$env:HOTR_BUILD_CHANNEL=$null
$env:HOTR_REVIEW401_BUILD_OUT=$buildFolder;$env:HOTR_REVIEW401_APK=Join-Path $work ('GoldenHeart_GameplayReview401'+$BuildSuffix+'.apk')
$utf8=[Text.UTF8Encoding]::new($false)
$review=Join-Path $target 'Verification\Review401'
New-Item -ItemType Directory -Force -Path $review,(Join-Path $review 'Editor')|Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review400\CheckedRoutes400.json') -Destination (Join-Path $review 'CheckedRoutes401.json') -Force
foreach($file in @('Level41_FallingEgg401.json','Level30_LaserBarrier401.json')){Copy-Item -LiteralPath (Join-Path $source ('Verification\Candidates\'+$file)) -Destination (Join-Path $review $file) -Force}
Copy-Item -LiteralPath (Join-Path $evidence 'FallingEggRoute401.json') -Destination (Join-Path $review 'FallingEggRoute401.json') -Force
foreach($relative in @('M46\Runtime','M48\Runtime','Gameplay\Art\Review401')){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Split-Path (Join-Path $target $relative)) -Recurse -Force}
foreach($relative in @('M48\M48Chapter01Boards.asset','Verification\ObstacleFixtures401.cs')){Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force}
foreach($relative in @('App\PreLevel\Runtime\ObstacleIntroductionRules.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\PlaybackPreparationJob79.cs','Verification\Editor\ObstacleIntroduction98Verification.cs')){
 Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ObstacleDeviceReview401.cs') -Destination (Join-Path $review 'ObstacleDeviceReview401.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'CampaignDeviceBuild401.cs') -Destination (Join-Path $review 'Editor\CampaignDeviceBuild401.cs') -Force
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
  [IO.File]::WriteAllText($path,$text.Replace($anchor,$anchor+"`n            if(HeartOfTheRain.Verification.CampaignDeviceBuild401.IsReviewBuild(report))"+$branch),$utf8)
 }
 $key=Join-Path $work 'review401-debug.keystore'
 $jdk='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK'
 if(-not(Test-Path -LiteralPath $key)){
  $keyArguments='-J-Duser.home=E:\HOTR_BuildTemp\Review401 -J-Djava.io.tmpdir=E:\HOTR_BuildTemp\Review401\Temp -genkeypair -keystore "'+$key+'" -storepass android -keypass android -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 1000 -dname "CN=Android Debug,O=Android,C=US"'
  $keyProcess=Start-Process -FilePath (Join-Path $jdk 'bin\keytool.exe') -ArgumentList $keyArguments -Wait -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $work 'DebugKey.stdout.txt') -RedirectStandardError (Join-Path $work 'DebugKey.stderr.txt')
  if($keyProcess.ExitCode -ne 0){throw 'E: QA debug certificate creation failed'}
 }
 $engine='E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe'
 foreach($phase in @('Prepare','Build')){
  $log=Join-Path $buildFolder ($phase+'.log')
  $unityArguments='-batchmode -nographics -quit -buildTarget Android -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -projectPath "'+$project+'" -executeMethod HeartOfTheRain.Verification.CampaignDeviceBuild401.'+$phase+' -logFile "'+$log+'"'
  $process=Start-Process -FilePath $engine -ArgumentList $unityArguments -Wait -PassThru -WindowStyle Hidden
  if($process.ExitCode -ne 0){throw ('QA '+$phase+' failed; see '+$log)}
 }
 $result=Get-Content -LiteralPath (Join-Path $buildFolder 'BuildReceipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($result.status -ne 'PASS_ISOLATED_REVIEW401'){throw ('QA build did not pass: '+$result.error)}
 'PASS_ISOLATED_REVIEW401: '+$env:HOTR_REVIEW401_APK
} finally {
 foreach($receipt in $receipts){$path=Join-Path $project $receipt.path;Copy-Item -LiteralPath (Join-Path $backup $receipt.path) -Destination $path -Force;if((Get-FileHash -LiteralPath $path).Hash -ne $receipt.sha256){throw ('QA clone restoration mismatch: '+$receipt.path)}}
 'Restored clone build settings and production build guards to their original hashes.'
}
