$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$clone='E:\HOTR_BuildTemp\Review331\Unity6'
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$target=Join-Path $clone 'Assets\HeartOfTheRain'
$report=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review338\Level27Candidate.json') -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL27_CANDIDATE' -or @($report.path).Count -ne 11){throw 'Checked route missing'}
$scene=Join-Path $target 'Verification\Review264\CandidateDevice264.unity'
if(-not ([IO.File]::ReadAllText($scene)).Contains('9754a6ee1b8d4165b9cce1f22e338027')){throw 'Review338 scene binding missing'}
foreach($relative in @('M47\Runtime\GameplayScreen.cs','M47\Runtime\GameplayHUD.cs','M46\Runtime\BoardPresentation.cs','M46\Runtime\M46AtlasBank.cs','M48\Runtime\AdvancedObstaclePresentationPure.cs')){
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $target $relative) -Force
}
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Level27DeviceHarness338.cs.txt'))
$pathLines=@($report.path|ForEach-Object {
    if($_.kind -notin @('swap','tap')){throw "Unsupported action $($_.kind)"}
    'new Move{kind="'+$_.kind+'",ax='+[int]$_.ax+',ay='+[int]$_.ay+',bx='+[int]$_.bx+',by='+[int]$_.by+'},'
})
$harness=Join-Path $target 'Verification\Review264\Level27DeviceHarness338.cs'
[IO.File]::WriteAllText($harness,$template.Replace('// PATH_FROM_NATIVE_REPORT',($pathLines -join "`n            ")),[Text.UTF8Encoding]::new($false))
Write-Output 'Refreshed Level 27 Android preview with bounded Rain Seeker and masked debris'
