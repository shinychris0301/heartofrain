from pathlib import Path
import hashlib, json, shutil, uuid

root = Path(__file__).resolve().parents[3]
source = root / 'Unity/Assets/HeartOfTheRain'
out = root / 'Verification/Evidence/GoldenHeart/Review459'
tools = Path(__file__).parent

def read(path):
    return path.read_text(encoding='utf-8-sig')

def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(value, encoding='utf-8')

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def metadata(path, folder=False):
    importer = 'folderAsset: yes\nDefaultImporter:\n' if folder else 'TextScriptImporter:\n'
    write(Path(str(path)+'.meta'), f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+importer+
          '  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')

def replace(path, old, new):
    data = read(path)
    assert data.count(old) == 1, (path, old)
    write(path, data.replace(old, new))

level_path = source / 'M47/Data/Levels/C01_L046.json'
legacy = source / 'Resources/HOTR_LegacyLevels459/C01_L046.json'
assert not legacy.exists()
legacy.parent.mkdir(parents=True)
shutil.copy2(level_path, legacy)
metadata(legacy.parent, True)
metadata(legacy)
old = json.loads(read(legacy))
layout_hashes = {f'{n:03}': digest(source/f'M47/Data/Levels/C01_L{n:03}.json') for n in range(1,51) if n!=46}
write(out/'Baseline.json',json.dumps(dict(level46SHA256=digest(legacy),otherLevels=layout_hashes),indent=2)+'\n')

level = dict(old)
fill = {(7,9):4,(4,8):2,(6,8):2,(0,7):1,(0,6):2}
assert {(p['x'],p['y']) for p in old['initialPowerUps']} == set(fill)
level['initialTiles'] = sorted(old['initialTiles'] + [dict(x=x,y=y,color=color) for (x,y),color in fill.items()], key=lambda p:(p['y'],p['x']))
level.update(initialPowerUps=[], cabinetColorVersion=1, emeraldVisualVersion449=1, refillBelowFixedObstacles=False)
level.update(revision='Review459 Level 46: clean opening and current obstacle behavior',
             obstaclePlacement='Nine 2x2 cabinets with colored lights and two ten-section emerald pillars.',
             cellOccupancy='90 active cells in the existing local layout.',
             lesson='Open the cabinets, match their remaining light colors and shorten the emerald pillars.',
             validation='Original local opening colors. Retains the existing board, moves and objectives.',
             difficultyIntent='24-move budget. Evaluate the new opening and obstacle rules in playtesting.',
             balancePass=dict(status='IN_REVIEW',scope='Review459 native and device evidence records automated solvability.'))
write(level_path,json.dumps(level,indent=2)+'\n')

model = source/'M46/Runtime/BoardModel.cs'
data = read(model)
data = data.replace('if(level.emeraldVisualVersion449!=0',
'''bool reviewedLevel46 = level.globalLevel == 46 && level.columns == 9 && level.rows == 10 &&
                level.activeCells.Length == 90 && level.obstacles.Length == 11 &&
                level.obstacles.Count(o => o.family == "emerald" && !o.horizontal && !o.reverse &&
                    o.hp == 10 && o.y == 0 && (o.x == 2 || o.x == 5)) == 2 &&
                level.obstacles.Count(o => o.family == "cabinet" && o.hp == 5) == 9 &&
                level.initialPowerUps.Length == 0 && !level.refillBelowFixedObstacles;
            if(reviewedLevel46 && level.emeraldVisualVersion449 == 1 && level.cabinetColorVersion != 1)
                throw new ArgumentException("Level 46 requires color-selective cabinets");
            if(!(reviewedLevel46 && level.emeraldVisualVersion449 == 1) && level.emeraldVisualVersion449!=0''',1)
data = data.replace('if(level.cabinetColorVersion!=0',
'''if(!(reviewedLevel46 && level.cabinetColorVersion == 1 && level.cabinetHitLimitPerTurn == 0) &&
               level.cabinetColorVersion!=0''',1)
write(model,data)
replace(source/'M47/Runtime/EmeraldColumnVisual417.cs',
        'l.globalLevel==37&&l.emeraldVisualVersion449==1',
        '(l.globalLevel==37||l.globalLevel==46)&&l.emeraldVisualVersion449==1')

versioned = source/'App/Profile/Runtime/VersionedLevel117.cs'
replace(versioned,'number==45?"HOTR_LegacyLevels457/C01_L045":null',
        'number==46?"HOTR_LegacyLevels459/C01_L046":null')
replace(versioned,'            if(a.globalLevel==44&&b.globalLevel==44)',
'''            if(a.globalLevel==46&&b.globalLevel==46)
                return a.columns==b.columns && a.rows==b.rows &&
                    a.activeCells.Select(c=>c.y*a.columns+c.x).OrderBy(k=>k)
                    .SequenceEqual(b.activeCells.Select(c=>c.y*b.columns+c.x).OrderBy(k=>k));
            if(a.globalLevel==44&&b.globalLevel==44)''')
replace(source/'Verification/Editor/VersionedLevel117Verification.cs',
        'new46.initialPowerUps.Length==5&&new46.obstacles',
        'new46.initialPowerUps.Length==0&&new46.initialTiles.Length==34&&\n                    new46.cabinetColorVersion==1&&new46.emeraldVisualVersion449==1&&!new46.refillBelowFixedObstacles&&new46.obstacles')

for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild458.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1']:
    data = read(root/'Verification/Tools/Review458'/name).replace('458','459').replace('Level45','Level46').replace('LEVEL45','LEVEL46').replace('Level 45','Level 46').replace('FortyFive459','FortySix459')
    if name == 'BuildDeviceReview.ps1':
        data = data.replace('C01_L045','C01_L046').replace('level=45','level=46').replace('firstEggs=$qualified.firstEggs;firstFloor=$qualified.firstFloor','firstLights=$qualified.firstLights;firstPillars=$qualified.firstPillars')
        data = data.replace("'Resources\\HOTR_LegacyLevels459'","'Resources\\HOTR_LegacyLevels458','Resources\\HOTR_LegacyLevels459'")
    if name == 'CollectDevice.ps1':
        data=data.replace('level46Started=$false','level47Started=$false').replace('worldCellY=10','worldCellY=9').replace('On-screen right margin beyond the corrected board; clamped from the removed cell center','On-screen right margin outside the Level 46 board').replace('first clean vertical swipe','first clean swap').replace('falling eggs,Guardian Seal rays,power absorption,retirement,purple floor,shell fragments','emerald rods, falling shards, cabinet lights, goal flights')
    if name == 'InstallAuto.ps1':
        data=data.replace('falling-egg QA build','emerald and cabinet preview')
    if name == 'RestoreManual.ps1':
        data=data.replace('level=45','level=46')
    if name == 'CleanupPriorQA.ps1':
        data=data.replace('@(457)','@(458)').replace('SupersededLevel45457','ApprovedLevel45458').replace('SupersededLevel45Review','ApprovedLevel45Review')
    write(tools/name.replace('458','459'),data)
write(out/'AutoMode.txt','auto')
write(out/'ManualMode.txt','manual')
print('Level 46 opening and obstacle updates prepared.')
