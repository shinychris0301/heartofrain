from pathlib import Path

here = Path(__file__).resolve().parent
previous = here.parent / 'Review459'
for name in ('BuildDeviceReview.ps1', 'CampaignDeviceBuild459.cs', 'CollectDevice.ps1',
             'InstallAuto.ps1', 'RestoreManual.ps1', 'CleanupPriorQA.ps1'):
    output = (previous / name).read_text(encoding='utf-8-sig')
    output = output.replace('459', '460').replace('LEVEL46', 'LEVEL47').replace('Level46', 'Level47').replace('Level 46', 'Level 47')
    output = output.replace(
        "$adb='E:\\AndroidDev\\Sdk\\platform-tools\\adb.exe'",
        "$adb='C:\\Program Files\\Unity\\Hub\\Editor\\2022.3.62f3\\Editor\\Data\\PlaybackEngines\\AndroidPlayer\\SDK\\platform-tools\\adb.exe';$env:ADB_SERVER_SOCKET='tcp:127.0.0.1:5052'")
    if name == 'BuildDeviceReview.ps1':
        output = output.replace('C01_L046', 'C01_L047').replace('level=46;', 'level=47;')
        output = output.replace(
            'firstLights=$qualified.firstLights;firstPillars=$qualified.firstPillars',
            'openingMoves=$level.movesProposal;firstCrates=$qualified.firstCrates;firstGhosts=$qualified.firstGhosts;firstFloor=$qualified.firstFloor')
        output = output.replace("'Resources\\HOTR_LegacyLevels460'", "'Resources\\HOTR_LegacyLevels459','Resources\\HOTR_LegacyLevels460'")
    if name == 'CollectDevice.ps1':
        output = output.replace('worldCellX=8;worldCellY=9;', '')
        output = output.replace('On-screen right margin outside the Level 47 board', 'Center cutout in the Level 47 board')
        output = output.replace('level47Started=$false', 'level48Started=$false')
        output = output.replace('emerald rods, falling shards, cabinet lights, goal flights', 'crate stages, Spirit Box collection, floor coverage')
    if name == 'InstallAuto.ps1':
        output = output.replace('emerald and cabinet preview', 'crate and Spirit Box preview')
    if name == 'RestoreManual.ps1':
        output = output.replace('level=46;', 'level=47;')
    if name == 'CleanupPriorQA.ps1':
        output = output.replace('@(458)', '@(459)').replace('SupersededLevel47Review', 'ApprovedLevel46Review')
    (here / name.replace('459', '460')).write_text(output, encoding='utf-8')

out = here.parents[1] / 'Evidence/GoldenHeart/Review460'
out.mkdir(parents=True, exist_ok=True)
(out/'AutoMode.txt').write_text('auto', encoding='utf-8')
(out/'ManualMode.txt').write_text('manual', encoding='utf-8')
