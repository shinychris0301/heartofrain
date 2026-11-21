param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\Projects\Heart_of_the_Rain\.verification-cache\Review264\Candidate\Game'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$tools = Join-Path $Root 'Verification\Tools\Review267'
$source = [IO.File]::ReadAllText((Join-Path $tools 'Level5DeviceHarness267.cs.txt'))
$source = $source.Replace('running the unshipped Level 5 floor candidate', 'running the integrated local Level 5 campaign asset')
$source = $source.Replace('uiAssets&&floorCandidate', 'uiAssets&&uiAssets.boards&&uiAssets.boards.levels[4]')
$source = $source.Replace('RunOne("level5",floorCandidate,5,"floor",58,Level5Opening,true)', 'RunOne("level5",uiAssets.boards.levels[4],5,"floor",58,Level5Opening,true)')
$source = $source.Replace('level.id=="C01_L005_FLOOR_CANDIDATE_R1"', 'level.id=="C01_L005"')
$source = $source.Replace('game.VerificationLevelOverride=level;', 'game.VerificationLevelOverride=null;')
$source = $source.Replace('PASS_ISOLATED_LEVEL5_ANDROID', 'PASS_ACTIVE_LEVEL5_ANDROID')
$source = $source.Replace('Review267_', 'Review267Active_')
$source = $source.Replace('Review267_DeviceChecks.json', 'Review267Active_DeviceChecks.json')
$target = Join-Path $tools 'Level5ActiveDeviceHarness267.cs.txt'
[IO.File]::WriteAllText($target, $source, [Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath $target -Destination (Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\CandidateDeviceHarness264.cs') -Force

$builder = [IO.File]::ReadAllText((Join-Path $tools 'Level5PhoneBuild267.cs.txt'))
$builder = $builder.Replace('integration267', 'integration267a').Replace('0.9.138-level5-candidate', '0.9.138-level5-active')
[IO.File]::WriteAllText((Join-Path $tools 'Level5ActivePhoneBuild267.cs.txt'), $builder, [Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $tools 'Level5ActivePhoneBuild267.cs.txt') -Destination (Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\Editor\CandidatePhoneBuild264.cs') -Force
Write-Output 'Prepared active Level 5 separate-package Android check.'
