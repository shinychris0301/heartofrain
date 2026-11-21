$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
if(-not(Test-Path -LiteralPath (Join-Path $clone 'ProjectSettings\ProjectVersion.txt'))){throw 'Isolated E: Unity clone missing'}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review345\Level33Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL33_SPIRIT_SOIL_CANDIDATE' -or @($report.path).Count -ne 14 -or $report.terminalMoves -ne 6){throw 'Level 33 candidate route has not passed'}
foreach($relative in @(
    'M46\Runtime\BoardModel.cs','M48\Runtime\CampaignValidationPure.cs',
    'M48\Runtime\AdvancedObstacleRulesPure.cs','M47\Runtime\GameplayScreen.cs',
    'M47\Runtime\CoveredFloorVisual255.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level33_SpiritSoil345.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L033.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level33DeviceHarness345.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level33DeviceHarness345.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level31DeviceHarness343.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e343031','9754a6ee1b8d4165b9cce1f22e345033')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if($sceneText.Contains('9754a6ee1b8d4165b9cce1f22e344032')){
    $sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e344032','9754a6ee1b8d4165b9cce1f22e345033').Replace('Level32DeviceHarness344','Level33DeviceHarness345')
}elseif($sceneText.Contains('9754a6ee1b8d4165b9cce1f22e343031')){
    $sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e343031','9754a6ee1b8d4165b9cce1f22e345033').Replace('Level31DeviceHarness343','Level33DeviceHarness345')
}elseif(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e345033')){throw 'Level 33 harness binding missing'}
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if($build.Contains('integration344') -and $build.Contains('HOTR_REVIEW344_APK')){
    $build=$build.Replace('integration344','integration345').Replace('HOTR_REVIEW344_','HOTR_REVIEW345_').Replace('0.9.172-level32-preview','0.9.173-level33-preview')
}elseif($build.Contains('integration343') -and $build.Contains('HOTR_REVIEW343_APK')){
    $build=$build.Replace('integration343','integration345').Replace('HOTR_REVIEW343_','HOTR_REVIEW345_').Replace('0.9.171-level31-preview','0.9.173-level33-preview')
}elseif(-not $build.Contains('integration345') -or -not $build.Contains('HOTR_REVIEW345_APK')){throw 'Unexpected isolated build template'}
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if($content.Contains('integration344')){
        $content=$content.Replace('integration344','integration345').Replace('HOTR_REVIEW344_BUILD','HOTR_REVIEW345_BUILD')
    }elseif($content.Contains('integration343')){
        $content=$content.Replace('integration343','integration345').Replace('HOTR_REVIEW343_BUILD','HOTR_REVIEW345_BUILD')
    }elseif(-not $content.Contains('integration345')){throw "Unexpected build guard $relative"}
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 33 Android preview'
