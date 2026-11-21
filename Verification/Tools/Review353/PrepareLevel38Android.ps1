$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review353\Level38Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL38_CANDIDATE' -or @($report.path).Count -ne 16 -or $report.terminalMoves -ne 11){throw 'Level 38 candidate route has not passed'}
if(-not(Test-Path -LiteralPath $target)){throw 'Existing E: isolated Unity clone missing'}
Copy-Item -LiteralPath (Join-Path $source 'M46\Runtime\BoardModel.cs') -Destination (Join-Path $target 'M46\Runtime\BoardModel.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'M47\Runtime\GameplayScreen.cs') -Destination (Join-Path $target 'M47\Runtime\GameplayScreen.cs') -Force
Copy-Item -LiteralPath (Join-Path $source 'Verification\Candidates\Level38_CrateCabinetFloor353.json') -Destination (Join-Path $target 'M47\Data\Levels\C01_L038.json') -Force
$review=Join-Path $target 'Verification\Review264'
$template=[IO.File]::ReadAllText((Join-Path $root 'Verification\Tools\Review351\Level36DeviceHarness351.cs.txt'))
foreach($pair in @(
    @('Level36DeviceHarness351','Level38DeviceHarness353'),@('Review351','Review353'),@('Level 36','Level 38'),
    @('levels[35]','levels[37]'),@('globalLevel==36','globalLevel==38'),@('initialLevel=36','initialLevel=38'),
    @('activeCells.Length==83','activeCells.Length==99'),@('movesProposal==30','movesProposal==27'),
    @('ghostbox','crate'),@('ghosts','crates'),@('Ghosts','Crates'),@('"ghost"','"crate"'),
    @('openingBoxes','openingCrateBodies'),
    @('sawSpiritRelease','sawCrateClear'),@('spirit_release','crate_clear'),
    @('CheckedPath.Length==26','CheckedPath.Length==16'),
    @('report.openingMoves==30','report.openingMoves==27'),
    @('report.openingCrates==24','report.openingCrates==40'),
    @('report.openingBulbs==40','report.openingBulbs==20'),
    @('report.openingFloor==79','report.openingFloor==95'),
    @('report.openingCrateBodies==19','report.openingCrateBodies==40'),
    @('report.openingCabinets==10','report.openingCabinets==5'),
    @('o.family=="crate")==19','o.family=="crate")==40'),
    @('o.family=="cabinet"&&o.hp==5)==10','o.family=="cabinet"&&o.hp==5)==5'),
    @('b.Goals["crate"]<24','b.Goals["crate"]<40'),
    @('p.family=="cabinet"&&p.IsAnchor)<10','p.family=="cabinet"&&p.IsAnchor)<5'),
    @('b.Goals["floor"]<79','b.Goals["floor"]<95'),
    @('report.terminalMoves==4','report.terminalMoves==11'),
    @('PASS_LEVEL36_ANDROID','PASS_LEVEL38_ANDROID'),
    @('FAIL_LEVEL36_ANDROID','FAIL_LEVEL38_ANDROID'),
    @('HOTR351 REPORT','HOTR353 REPORT')
)){
    if(-not $template.Contains($pair[0])){throw "Missing Level 36 harness token $($pair[0])"}
    $template=$template.Replace($pair[0],$pair[1])
}
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$template=$template.Replace('// PATH_FROM_MODEL_REPORT',($pathLines -join "`n            "))
$harness=Join-Path $review 'Level38DeviceHarness353.cs'
[IO.File]::WriteAllText($harness,$template,[Text.UTF8Encoding]::new($false))
$meta=[IO.File]::ReadAllText((Join-Path $review 'Level37DeviceHarness352.cs.meta')).Replace('9754a6ee1b8d4165b9cce1f22e352037','9754a6ee1b8d4165b9cce1f22e353038')
[IO.File]::WriteAllText($harness+'.meta',$meta,[Text.UTF8Encoding]::new($false))
$scene=Join-Path $review 'CandidateDevice264.unity';$sceneText=[IO.File]::ReadAllText($scene)
if(-not $sceneText.Contains('9754a6ee1b8d4165b9cce1f22e352037')){throw 'Level 37 prior harness binding missing'}
$sceneText=$sceneText.Replace('9754a6ee1b8d4165b9cce1f22e352037','9754a6ee1b8d4165b9cce1f22e353038').Replace('Level37DeviceHarness352','Level38DeviceHarness353')
[IO.File]::WriteAllText($scene,$sceneText,[Text.UTF8Encoding]::new($false))
$buildFile=Join-Path $review 'Editor\CandidatePhoneBuild264.cs';$build=[IO.File]::ReadAllText($buildFile)
if(-not $build.Contains('integration352') -or -not $build.Contains('HOTR_REVIEW352_APK')){throw 'Unexpected isolated build template'}
$build=$build.Replace('integration352','integration353').Replace('HOTR_REVIEW352_','HOTR_REVIEW353_').Replace('0.9.178-level37-preview','0.9.179-level38-preview')
[IO.File]::WriteAllText($buildFile,$build,[Text.UTF8Encoding]::new($false))
foreach($relative in @('App\Advertising\Editor\AdvertisingBuild107.cs','App\ServerGameplay\Editor\StagingServerBuild104.cs','App\ServerGameplay\Editor\SdkCheckoutBuild125.cs')){
    $file=Join-Path $target $relative;$content=[IO.File]::ReadAllText($file)
    if(-not $content.Contains('integration352')){throw "Unexpected build guard $relative"}
    $content=$content.Replace('integration352','integration353').Replace('HOTR_REVIEW352_BUILD','HOTR_REVIEW353_BUILD')
    [IO.File]::WriteAllText($file,$content,[Text.UTF8Encoding]::new($false))
}
Write-Output 'Prepared E: isolated Level 38 Android preview'
