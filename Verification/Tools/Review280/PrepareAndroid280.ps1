param([string]$Root='E:\Projects\Heart_of_the_Rain',
      [string]$Clone='E:\HOTR_BuildTemp\Review268\Unity')
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if([IO.Path]::GetFullPath($Root) -ne 'E:\Projects\Heart_of_the_Rain' -or
   [IO.Path]::GetFullPath($Clone) -ne 'E:\HOTR_BuildTemp\Review268\Unity'){
    throw 'Only the reviewed E: source and isolated preview clone are allowed.'
}
$scene=Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\CandidateDevice264.unity'
if(-not (Test-Path -LiteralPath $scene)){throw 'Isolated gameplay scene missing'}
$sceneMeta=[IO.File]::ReadAllText("$scene.meta")
$sceneGuid=[regex]::Match($sceneMeta,'(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
if($sceneGuid.Length -ne 32){throw 'Isolated scene GUID missing'}
$settingsPath=Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset'
$settings=[IO.File]::ReadAllText($settingsPath)
if(-not $settings.Contains('  m_Scenes:')){throw 'Editor build scenes missing'}
$settings=[regex]::Replace($settings,
    '(?m)^  - enabled: [01]\r?\n    path: Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264\.unity\r?\n    guid: [0-9a-f]{32}\r?\n?','')
$settings=[regex]::Replace($settings,'(?m)^  - enabled: 1$','  - enabled: 0')
$candidateScene="  m_Scenes:`r`n  - enabled: 1`r`n    path: Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264.unity`r`n    guid: $sceneGuid"
$settings=$settings.Replace('  m_Scenes:',$candidateScene)
[IO.File]::WriteAllText($settingsPath,$settings,[Text.UTF8Encoding]::new($false))
$source=Join-Path $Root 'Verification\Campaign\Review280\C01_L010_Candidate.json'
$target=Join-Path $Clone 'Assets\HeartOfTheRain\M47\Data\Levels\C01_L010.json'
Copy-Item -LiteralPath $source -Destination $target -Force
Copy-Item -LiteralPath (Join-Path $Root 'Verification\Tools\Review280\Level10AndroidHarness.cs.txt') `
    -Destination (Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\CandidateDeviceHarness264.cs') -Force
$builder=[IO.File]::ReadAllText((Join-Path $Root 'Verification\Tools\Review268\Level6PhoneBuild268.cs.txt'))
$builder=$builder.Replace('HOTR_REVIEW268_', 'HOTR_REVIEW280_')
$builder=$builder.Replace('com.heartoftherain.integration268', 'com.heartoftherain.integration280')
$builder=$builder.Replace('0.9.138-level6-candidate', '0.9.140-level10-preview')
$builder=$builder.Replace('Only the Level 6 test harness may compile', 'Only the Level 10 test harness may compile')
$builder=$builder.Replace('HOTR268 BUILD', 'HOTR280 BUILD')
[IO.File]::WriteAllText((Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\Editor\CandidatePhoneBuild264.cs'),$builder,[Text.UTF8Encoding]::new($false))
$guardPath=Join-Path $Clone 'Assets\HeartOfTheRain\App\Advertising\Editor\AdvertisingBuild107.cs'
$guard=[IO.File]::ReadAllText($guardPath)
if(-not $guard.Contains('HOTR_REVIEW279_BUILD') -or -not $guard.Contains('com.heartoftherain.integration279')){
    throw 'Unexpected isolated build guard; stop before changing it.'
}
$guard=$guard.Replace('HOTR_REVIEW279_BUILD','HOTR_REVIEW280_BUILD').Replace('com.heartoftherain.integration279','com.heartoftherain.integration280')
[IO.File]::WriteAllText($guardPath,$guard,[Text.UTF8Encoding]::new($false))
'Prepared separate Level 10 Safe Android preview; main campaign file unchanged.'
