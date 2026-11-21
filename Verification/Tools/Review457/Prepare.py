from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review457';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert s.count(a)==1,(rel,a);write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L045.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M47/Runtime/GameplayScreen.cs']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for rel in files:
 p=OUT/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/rel,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved44.json',json.dumps(dict(level=44,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L044.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review456/GoldenHeart_GameplayReview456A.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels457/C01_L045.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L045.json',old)
for p,folder in [(old.parent,True),(old,False)]:write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
l=json.loads(read(old));extra=[t for t in l['initialTiles'] if t['x']==8]
l.update(revision='Review457 Level45: clean native corridor, falling eggs, rightward Guardian Seals and timed purple floor',initialTiles=[dict(x=x,y=y,color=5 if (x+y)%2 else 4) for y in [9,10] for x in range(1,8)]+extra,initialPowerUps=[],fallingEggs=True,laserPowerBarriers=True,guardianSealVersion442=1,guardianRayDirection452=1,floorTransportVersion=3,refillBelowFixedObstacles=False)
# Native top row is blue/yellow/blue/... and the lower row is the inverse.
for t in l['initialTiles']:
 if t['x']<=7:t['color']=5 if (t['x']+t['y'])%2 else 4
l['lesson']='Open the egg bank with ordinary matches, avoid the seals\' red threads and spread the purple floor from covered cells.'
l['validation']='Reviewed raw native opening:8columns/83cells,20 moves,63 eggs,two seals,81 floor targets andfive incoming event seekers. Retained9-column/85-cell adaptation adds two precovered top cells. Five starters removed;two native bottom seeds start empty. No audited native turn ledger exists for45; exact later parity and human balance remain unproven.'
l['balancePass']={'status':'IN_REVIEW','scope':'Native and Android qualification pending; raw native observations are qualified separately from canonical level ledgers.'}
write(SRC/'M47/Data/Levels/C01_L045.json',json.dumps(l,indent=2)+'\n')
edit('M47/Runtime/GameplayScreen.cs','board.Level.globalLevel==43||board.Level.globalLevel==44)&&board.Level.fallingEggs','board.Level.globalLevel==43||board.Level.globalLevel==44||board.Level.globalLevel==45)&&board.Level.fallingEggs')
edit('M46/Runtime/BoardModel.cs','level.floorTransportVersion==3&&level.globalLevel!=38','level.floorTransportVersion==3&&level.globalLevel!=38&&level.globalLevel!=45')
valid='level.globalLevel==45&&level.guardianRayDirection452==1&&level.guardianSealVersion442==1&&level.laserPowerBarriers&&level.fallingEggs&&level.floorTransportVersion==3&&!level.refillBelowFixedObstacles&&level.columns==9&&level.rows==11&&level.activeCells.Length==85&&level.initialPowerUps.Length==0&&level.obstacles.Length==65&&level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&level.obstacles.Count(o=>o.family=="laser"&&o.hp==3&&o.x==0&&(o.y==2||o.y==5))==2'
p=SRC/'M46/Runtime/BoardModel.cs';s=read(p)
for prefix in ['if(level.guardianRayDirection452!=0','if(level.guardianSealVersion442!=0']:
 line=next(x for x in s.splitlines() if x.strip().startswith(prefix));end=line.index(')throw');condition=line[line.index('if(')+3:end];new=line[:line.index('if(')]+'if(('+condition+')&&!('+valid+'))'+line[end+1:];s=s.replace(line,new)
write(p,s)
edit('M46/Runtime/BoardPresentation.cs','int Rank(string family)=>family=="crate"?0:family=="laser"?1:2;','int Rank(string family)=>family==(rows==11?"egg":"crate")?0:family=="laser"?1:2;')
edit('App/Profile/Runtime/VersionedLevel117.cs','number==44?"HOTR_LegacyLevels456/C01_L044":null','number==44?"HOTR_LegacyLevels456/C01_L044":number==45?"HOTR_LegacyLevels457/C01_L045":null')
anchor='if(a.globalLevel==44&&b.globalLevel==44)'
edit('App/Profile/Runtime/VersionedLevel117.cs',anchor,'if(a.globalLevel==45&&b.globalLevel==45){a.floorTransportVersion=b.floorTransportVersion=0;a.guardianSealVersion442=b.guardianSealVersion442=0;a.guardianRayDirection452=b.guardianRayDirection452=0;a.laserPowerBarriers=b.laserPowerBarriers=false;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.Where(t=>t.x!=0||t.y>1).OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}\n            '+anchor)
edit('Verification/Editor/VersionedLevel117Verification.cs','new45.initialPowerUps.Length==5&&','new45.initialPowerUps.Length==0&&new45.initialTiles.Length==16&&new45.fallingEggs&&new45.laserPowerBarriers&&new45.guardianSealVersion442==1&&new45.guardianRayDirection452==1&&new45.floorTransportVersion==3&&!new45.refillBelowFixedObstacles&&')
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild456.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(ROOT/'Verification/Tools/Review456'/name).replace('456','457').replace('FortyFour457','FortyFive457').replace('Level44','Level45').replace('Level 44','Level 45').replace('LEVEL44','LEVEL45')
 write(T/name.replace('456','457'),s)
p=T/'BuildDeviceReview.ps1';s=read(p).replace('level=44','level=45').replace('C01_L044','C01_L045').replace('firstLights=$qualified.firstLights','firstFloor=$qualified.firstFloor').replace("'Resources\\HOTR_LegacyLevels457'","'Resources\\HOTR_LegacyLevels456','Resources\\HOTR_LegacyLevels457'");write(p,s)
p=T/'RestoreManual.ps1';write(p,read(p).replace('level=44','level=45'))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(455)','@(456)'))
p=T/'RunRegressions.ps1';s=read(p).replace("$From='Level43'","$From='Level44'").replace("@(@{name='Level43'","@(@{name='Level44';method='LevelFortyFour456Verification';variable='HOTR_REVIEW456_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level43'");write(p,s)
for name in ['AutoMode.txt','ManualMode.txt']:write(OUT/name,'auto' if name.startswith('Auto') else 'manual')
write(OUT/'LegacyHash.json',json.dumps(dict(sha256=sha(old)),indent=2));print('Prepared Level45;priorSHA256',sha(old))
