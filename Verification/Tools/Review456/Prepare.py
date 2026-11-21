from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review456';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert s.count(a)==1,(rel,a);write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L044.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M47/Runtime/GameplayScreen.cs']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for rel in files:
 p=OUT/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/rel,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved43.json',json.dumps(dict(level=43,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L043.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review455/GoldenHeart_GameplayReview455A.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels456/C01_L044.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L044.json',old)
for p,folder in [(old.parent,True),(old,False)]:write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
l=json.loads(read(old));colors=[2,2,4,4,2,4,2,2]
l.update(revision='Review456 Level44: clean pre-event colors, falling eggs and color-selective four-light cabinets',initialTiles=[dict(x=8,y=9-r,color=c) for r,c in enumerate(colors)],initialPowerUps=[],fallingEggs=True,cabinetColorVersion=1,cabinetHitLimitPerTurn=0,refillBelowFixedObstacles=False)
l['lesson']='Match in the right lane to reach the eggs. Open each cabinet, then collect its four colored lights.'
l['validation']='Exact native80-cell mask,19 moves,48 eggs,six2x2 cabinets and24 lights. Eight ordinary colors recovered before SkyDrop placement. Five event seekers and timedTNT excluded; native aided22-move Continue win is not an unaided balance target.'
l['balancePass']={'status':'IN_REVIEW','scope':'Native and Android qualification pending; exact later RNG and human balance remain unproven.'}
write(SRC/'M47/Data/Levels/C01_L044.json',json.dumps(l,indent=2)+'\n')
edit('M47/Runtime/GameplayScreen.cs','board.Level.globalLevel==42||board.Level.globalLevel==43)&&board.Level.fallingEggs','board.Level.globalLevel==42||board.Level.globalLevel==43||board.Level.globalLevel==44)&&board.Level.fallingEggs')
edit('M46/Runtime/BoardModel.cs','level.globalLevel!=36&&level.globalLevel!=38)||level.cabinetHitLimitPerTurn','level.globalLevel!=36&&level.globalLevel!=38&&level.globalLevel!=44)||level.cabinetHitLimitPerTurn')
edit('M46/Runtime/BoardModel.cs','level.globalLevel==23||level.globalLevel==34?6:4','level.globalLevel==23||level.globalLevel==34||level.globalLevel==44?6:4')
edit('M46/Runtime/BoardPresentation.cs','CabinetColors431&&goals.Length==2&&goals[0].family=="crate"&&goals[1].family=="rainlight"','CabinetColors431&&goals.Length==2&&(goals[0].family=="crate"||goals[0].family=="egg")&&goals[1].family=="rainlight"')
edit('App/Profile/Runtime/VersionedLevel117.cs','number==43?"HOTR_LegacyLevels455/C01_L043":null','number==43?"HOTR_LegacyLevels455/C01_L043":number==44?"HOTR_LegacyLevels456/C01_L044":null')
anchor='if(a.globalLevel==43&&b.globalLevel==43)'
edit('App/Profile/Runtime/VersionedLevel117.cs',anchor,'if(a.globalLevel==44&&b.globalLevel==44){a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}\n            '+anchor)
edit('Verification/Editor/VersionedLevel117Verification.cs','new44.initialPowerUps.Length==6&&','new44.initialPowerUps.Length==0&&new44.initialTiles.Length==8&&new44.fallingEggs&&new44.cabinetColorVersion==1&&new44.cabinetHitLimitPerTurn==0&&!new44.refillBelowFixedObstacles&&')
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild455.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(ROOT/'Verification/Tools/Review455'/name).replace('455','456').replace('FortyThree456','FortyFour456').replace('Level43','Level44').replace('Level 43','Level 44').replace('LEVEL43','LEVEL44')
 write(T/name.replace('455','456'),s)
p=T/'BuildDeviceReview.ps1';s=read(p).replace('level=43','level=44').replace('C01_L043','C01_L044').replace('firstBeds=$qualified.firstBeds','firstLights=$qualified.firstLights').replace("'Resources\\HOTR_LegacyLevels456'","'Resources\\HOTR_LegacyLevels455','Resources\\HOTR_LegacyLevels456'");write(p,s)
p=T/'RestoreManual.ps1';write(p,read(p).replace('level=43','level=44'))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(454)','@(455)'))
p=T/'RunRegressions.ps1';s=read(p).replace("$From='Level42'","$From='Level43'").replace("@(@{name='Level42'","@(@{name='Level43';method='LevelFortyThree455Verification';variable='HOTR_REVIEW455_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level42'");write(p,s)
for name in ['AutoMode.txt','ManualMode.txt']:write(OUT/name,'auto' if name.startswith('Auto') else 'manual')
write(OUT/'LegacyHash.json',json.dumps(dict(sha256=sha(old)),indent=2))
print('Prepared Level44 clean opening and cabinets. PriorSHA256',sha(old))
