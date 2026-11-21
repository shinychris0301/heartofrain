param(
    [string]$Root = 'E:\Projects\Heart_of_the_Rain',
    [string]$Clone = 'E:\Projects\Heart_of_the_Rain\.verification-cache\Review264\Candidate\Game'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$tools = Join-Path $Root 'Verification\Tools\Review267'
$source = [System.IO.File]::ReadAllText((Join-Path $Root 'Verification\Tools\Review266\Level3DeviceHarness266.cs.txt'))
$source = $source.Replace('level3', 'level5').Replace('Level3', 'Level5').Replace('Review266', 'Review267').Replace('HOTR266', 'HOTR267')
$source = $source.Replace('Isolated Android GameplayScreen running active campaign Level 3.', 'Isolated Android GameplayScreen running the unshipped Level 5 floor candidate.')
$source = $source.Replace('uiAssets&&uiAssets.boards&&uiAssets.boards.levels[2]', 'uiAssets&&floorCandidate')
$source = $source.Replace('RunOne("level5",uiAssets.boards.levels[2],3,"crate",40,Level5Opening,true)', 'RunOne("level5",floorCandidate,5,"floor",58,Level5Opening,true)')
$source = $source.Replace('level.id=="C01_L"+levelNumber.ToString("D3")', 'level.id=="C01_L005_FLOOR_CANDIDATE_R1"')
$source = $source.Replace('game.VerificationLevelOverride=null;', 'game.VerificationLevelOverride=level;')
$source = $source.Replace('model.Level.rows==9', 'model.Level.rows==11').Replace('model.Moves==30', 'model.Moves==25')
$source = $source.Replace('int budget=30;', 'int budget=25;')
$source = $source.Replace('Active Level 3 campaign asset is missing', 'Level 5 floor candidate asset is missing')
$source = $source.Replace('PASS_ACTIVE_GAMEPLAY_REFERENCE_GAPS', 'PASS_ISOLATED_LEVEL5_ANDROID')
$harness = Join-Path $tools 'Level5DeviceHarness267.cs.txt'
[System.IO.File]::WriteAllText($harness, $source, [System.Text.UTF8Encoding]::new($false))

$builder = [System.IO.File]::ReadAllText((Join-Path $Root 'Verification\Tools\Review266\Level3PhoneBuild266.cs.txt'))
$builder = $builder.Replace('integration266', 'integration267').Replace('0.9.138-level3-test', '0.9.138-level5-candidate')
$builder = $builder.Replace('PASS_ISOLATED_PHONE_PREVIEW264', 'PASS_ISOLATED_PHONE_PREVIEW267')
[System.IO.File]::WriteAllText((Join-Path $tools 'Level5PhoneBuild267.cs.txt'), $builder, [System.Text.UTF8Encoding]::new($false))

$candidate = 'C01_L005_FloorCandidate_R1.json'
$sourceData = Join-Path $Root "Unity\Assets\HeartOfTheRain\M47\Data\Levels\$candidate"
$cloneData = Join-Path $Clone "Assets\HeartOfTheRain\M47\Data\Levels\$candidate"
Copy-Item -LiteralPath $sourceData -Destination $cloneData -Force
Copy-Item -LiteralPath ($sourceData + '.meta') -Destination ($cloneData + '.meta') -Force
Copy-Item -LiteralPath $harness -Destination (Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\CandidateDeviceHarness264.cs') -Force
Copy-Item -LiteralPath (Join-Path $tools 'Level5PhoneBuild267.cs.txt') -Destination (Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\Editor\CandidatePhoneBuild264.cs') -Force
$scene = Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264\CandidateDevice264.unity'
$sceneText = [System.IO.File]::ReadAllText($scene)
$sceneText = $sceneText.Replace('914e8ad6fb99478a9e3209a348cc7b11', 'c7d03e4bd3c548fcad4951d396f0309a')
[System.IO.File]::WriteAllText($scene, $sceneText, [System.Text.UTF8Encoding]::new($false))
Write-Output 'Prepared isolated Level 5 Android harness and scene on E:.'
