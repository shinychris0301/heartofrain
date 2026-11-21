from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review452';TOOLS=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert a in s,rel;write(p,s.replace(a,b))
files=['M46/Runtime/BoardModel.cs','M46/Runtime/LaserBarrier401.cs','M46/Runtime/BoardPresentation.cs','M48/Runtime/GuardianSealPresentation442.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/PlaybackPreparationJob79.cs','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M47/Data/Levels/C01_L040.json']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for f in files:
 p=OUT/'SourceBaseline'/f;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/f,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved39.json',json.dumps(dict(level=39,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L039.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review451/GoldenHeart_GameplayReview451A.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels452/C01_L040.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L040.json',old)
for p,folder in [(old.parent,True),(old,False)]:
 write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
l=json.loads(read(old));tiles=[t for t in l['initialTiles'] if t['x']==1]
rows=[[5,2,5,5,1,1,2],[4,1,2,5,4,2,5],[1,5,5,1,4,4,5],[4,1,4,5,5,2],[1,4,1,4,2],[1,1,2,5],[5,4,1],[1,2],[4],[]]
for r,row in enumerate(rows):
 for c,color in enumerate(row):tiles.append(dict(x=c+2,y=9-r,color=color))
l.update(revision='Review452 Level40: left-mounted rightward Guardian Seals, fixed reinforced crates and timed protected soil',initialTiles=sorted(tiles,key=lambda t:(t['y'],t['x'])),initialPowerUps=[],laserPowerBarriers=True,guardianSealVersion442=1,guardianRayDirection452=1,anchoredCrates=True,soilClearVersion443=1,refillBelowFixedObstacles=False,formations=[])
l['validation']='9-column/84-cell adaptation retains18 moves,28 reinforced crates,two3-hit seals and28 protected soil. All42 clean reference colors mapped;10 extra-lane colors retained. Timed Bomb Hill orb removed;no stock tool granted. Human difficulty/refill parity unproven.'
l['integrationNotes']=['Native8x10/74 differs from retained9x10/84 adaptation. Native clear used17 moves,one timed orb andtwo owned Hammers.','Known obstacle families do not repeat tutorials. Gameplay/profile/catalog integration is outside this isolated review.']
write(SRC/'M47/Data/Levels/C01_L040.json',json.dumps(l,indent=2)+'\n')
edit('M46/Runtime/BoardModel.cs','public int guardianSealVersion442;','public int guardianSealVersion442;public int guardianRayDirection452;')
edit('M46/Runtime/BoardModel.cs','if(level.guardianSealVersion442!=0','if(level.guardianRayDirection452!=0&&(level.guardianRayDirection452!=1||level.globalLevel!=40||level.guardianSealVersion442!=1||!level.laserPowerBarriers||!level.anchoredCrates||level.refillBelowFixedObstacles||level.soilClearVersion443!=1||level.columns!=9||level.rows!=10||level.activeCells.Length!=84||level.initialPowerUps.Length!=0||level.obstacles.Length!=30||level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)!=28||level.obstacles.Count(o=>o.family=="laser"&&o.hp==3&&o.x==0&&(o.y==3||o.y==6))!=2))throw new ArgumentException("Unsupported rightward Guardian definition");\n            if(level.guardianSealVersion442!=0')
edit('M46/Runtime/BoardModel.cs','level.globalLevel==30&&level.guidedLaserOpening442||level.globalLevel==35','level.globalLevel==40&&level.guardianRayDirection452==1||level.globalLevel==30&&level.guidedLaserOpening442||level.globalLevel==35')
edit('M46/Runtime/BoardModel.cs','level.globalLevel!=34&&level.globalLevel!=39)','level.globalLevel!=34&&level.globalLevel!=39&&level.globalLevel!=40)')
edit('M46/Runtime/BoardModel.cs','level.globalLevel==34||level.globalLevel==39?10:9','level.globalLevel==34||level.globalLevel==39||level.globalLevel==40?10:9')
edit('M46/Runtime/LaserBarrier401.cs','if(x>=laser.x-.5f)continue;','if(Level.guardianRayDirection452==1?x<=laser.x+.5f:x>=laser.x-.5f)continue;')
edit('M46/Runtime/BoardPresentation.cs','public bool laserPowerBarriers;','public bool laserPowerBarriers;public bool GuardianRight452;')
edit('M48/Runtime/GuardianSealPresentation442.cs','float width=p.x+.5f,center=(p.x-.5f)*.5f;','float width=GuardianRight452?columns-1.5f-p.x:p.x+.5f,center=GuardianRight452?(p.x+columns-.5f)*.5f:(p.x-.5f)*.5f;')
edit('M47/Runtime/GameplayScreen.cs','GuardianSeal442=board.Level.guardianSealVersion442==1,','GuardianSeal442=board.Level.guardianSealVersion442==1,GuardianRight452=board.Level.guardianRayDirection452==1,')
edit('M47/Runtime/PlaybackPreparationJob79.cs','laserPowerBarriers=source.laserPowerBarriers,','laserPowerBarriers=source.laserPowerBarriers,guardianRayDirection452=source.guardianRayDirection452,')
edit('App/Profile/Runtime/VersionedLevel117.cs','number==39?"HOTR_LegacyLevels451/C01_L039":null','number==39?"HOTR_LegacyLevels451/C01_L039":number==40?"HOTR_LegacyLevels452/C01_L040":null')
edit('App/Profile/Runtime/VersionedLevel117.cs','if(a.globalLevel==39&&b.globalLevel==39)return','if(a.globalLevel==40&&b.globalLevel==40)return a.columns==b.columns&&a.rows==b.rows&&a.activeCells.Select(c=>c.y*a.columns+c.x).OrderBy(k=>k).SequenceEqual(b.activeCells.Select(c=>c.y*b.columns+c.x).OrderBy(k=>k));\n            if(a.globalLevel==39&&b.globalLevel==39)return')
edit('Verification/Editor/VersionedLevel117Verification.cs','new40.initialPowerUps.Length==1&&','new40.initialPowerUps.Length==0&&new40.initialTiles.Length==52&&new40.guardianRayDirection452==1&&new40.guardianSealVersion442==1&&new40.laserPowerBarriers&&new40.anchoredCrates&&new40.soilClearVersion443==1&&!new40.refillBelowFixedObstacles&&')
for p in (ROOT/'Verification/Tools/Review451').iterdir():
 if p.name=='WriteFindings.py':continue
 s=read(p).replace('451','452').replace('ThirtyNine','Forty').replace('Level39','Level40').replace('Level 39','Level 40').replace('LEVEL39','LEVEL40')
 write(TOOLS/p.name.replace('451','452'),s)
p=TOOLS/'RunRegressions.ps1';s=read(p).replace("$From='Level38'","$From='Level39'").replace("@(@{name='Level38'","@(@{name='Level39';method='LevelThirtyNine451Verification';variable='HOTR_REVIEW451_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level38'");write(p,s)
p=TOOLS/'CleanupPriorQA.ps1';write(p,read(p).replace('@(450)','@(451)'))
p=TOOLS/'BuildDeviceReview.ps1';s=read(p).replace("level=39","level=40").replace('C01_L039','C01_L040').replace(';firstGhosts=$qualified.firstGhosts;firstPillars=$qualified.firstPillars;firstSoil=$qualified.firstSoil',';firstCrates=$qualified.firstCrates;firstSoil=$qualified.firstSoil').replace("'Resources\\HOTR_LegacyLevels452'","'Resources\\HOTR_LegacyLevels451','Resources\\HOTR_LegacyLevels452'");write(p,s)
print('Prepared guarded Level40 data,model/presentation direction,version recovery and QA scaffold. LegacySHA256',sha(old))
