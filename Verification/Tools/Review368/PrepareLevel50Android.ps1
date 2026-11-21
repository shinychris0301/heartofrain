$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review368\Level50AssistedPreflight.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL50_PREFLIGHT' -or $report.bestEggs -ne 0 -or
   $report.bestCoins -ne 0 -or $report.bestBulbs -ne 0 -or $report.bestFloor -ne 0 -or
   $report.bestVacant -ne 0 -or @($report.path).Count -ne 39){throw 'Level 50 model route must pass first'}
if(-not (Test-Path -LiteralPath $target)){throw 'Isolated Unity clone missing'}
foreach($relative in @('M46\Runtime\BoardModel.cs','M48\Runtime\AdvancedObstacleRulesPure.cs',
    'M48\Runtime\SafeCoinRules280.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ActiveBoardVisual281.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level50_EggSafeFloor44Moves368.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L050.json') -Force
$review=Join-Path $target 'Verification\Review264'
$oldGuid='9754a6ee1b8d4165b9cce1f22e365049'
$newGuid='9754a6ee1b8d4165b9cce1f22e368050'
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review368\Level50DeviceHarness368.cs'))
$moves=@($report.path|ForEach-Object{
    if($_.kind -notin @('swap','tap')){throw "Unsupported move $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$text=$template.Replace('/* REVIEW368_PATH */',($moves -join "`n            "))
if($text.Contains('REVIEW368_PATH')){throw 'Checked path injection failed'}
$harness=Join-Path $review 'Level50DeviceHarness368.cs'
[IO.File]::WriteAllText($harness,$text,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level49DeviceHarness365.cs.meta'))
if(-not $meta.Contains($oldGuid)){throw 'Prior harness GUID differs'}
[IO.File]::WriteAllText($harness+'.meta',$meta.Replace($oldGuid,$newGuid),[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains($oldGuid)){throw 'Prior scene binding missing'}
[IO.File]::WriteAllText($scene,$sceneText.Replace($oldGuid,$newGuid).Replace('Level49DeviceHarness365','Level50DeviceHarness368'),[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration365') -or -not $build.Contains('HOTR_REVIEW365_APK')){throw 'Unexpected build template'}
[IO.File]::WriteAllText($buildFile,$build.Replace('integration365','integration368').Replace('HOTR_REVIEW365_','HOTR_REVIEW368_').Replace('0.9.190-level49-preview','0.9.191-level50-preview'),[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration365')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content.Replace('integration365','integration368').Replace('HOTR_REVIEW365_BUILD','HOTR_REVIEW368_BUILD'),[Text.UTF8Encoding]::new($false))
}
Write-Output "Prepared isolated Level 50 Android preview with $(@($report.path).Count) checked actions"
