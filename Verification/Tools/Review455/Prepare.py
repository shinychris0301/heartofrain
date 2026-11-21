from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review455';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert s.count(a)==1,(rel,a);write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L043.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/SpiritRefill439.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedGrassBed413.cs']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for rel in files:
 p=OUT/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/rel,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved42.json',json.dumps(dict(level=42,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L042.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review454/GoldenHeart_GameplayReview454A.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels455/C01_L043.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L043.json',old)
for p,folder in [(old.parent,True),(old,False)]:write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
colors=[[5,5,4,2,1,2,5,1,2],[2,4,1,2,4,1,4,2,4],[1,2,2,4,5,1,4,1,1]]
l=json.loads(read(old));l.update(revision='Review455 Level43: falling eggs, connected grass transit and clean reference opening',initialTiles=[dict(x=x,y=y,color=c) for y,row in enumerate(colors) for x,c in enumerate(row)],fallingEggs=True,eggBedTransportVersion455=1,refillBelowFixedObstacles=False,formations=[])
l['lesson']='Open the grass beds with adjacent matches, then use earned powers to reach the falling eggs.'
l['gravity']='Top-fed gravity through covered grass transit slots; beds remain fixed and moving bodies travel behind them.'
l['validation']='Reviewed native full9x11/99-cell opening,16 moves,36 eggs,36 one-hit beds and27 ordinary colors. No starting powers. Native first turn leaves35 eggs/32 beds; later refill and human balance remain unproven.'
l['balancePass']={'status':'IN_REVIEW','scope':'Native/Android qualification pending; the native16-move clear usedone owned Book shuffle.'}
write(SRC/'M47/Data/Levels/C01_L043.json',json.dumps(l,indent=2)+'\n')
edit('M46/Runtime/BoardModel.cs','public int spiritRefillVersion;','public int spiritRefillVersion;\n        // Level43: eggs and tiles travel behind fixed grass beds, with top-edge births only.\n        public int eggBedTransportVersion455;')
anchor='if(level.spiritRefillVersion!=0&&'
validation='if(level.eggBedTransportVersion455!=0&&(level.eggBedTransportVersion455!=1||level.globalLevel!=43||level.columns!=9||level.rows!=11||level.activeCells.Length!=99||!level.fallingEggs||level.refillBelowFixedObstacles||level.initialPowerUps.Length!=0||level.obstacles.Length!=72||level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)!=36||level.obstacles.Count(o=>o.family=="violet"&&o.hp==1)!=36))throw new ArgumentException("Unsupported Level43 covered-bed transport");\n            '
edit('M46/Runtime/BoardModel.cs',anchor,validation+anchor)
p=SRC/'M46/Runtime/BoardModel.cs';s=read(p);assert s.count('Level.spiritRefillVersion==1')==3;s=s.replace('Level.spiritRefillVersion==1','(Level.spiritRefillVersion==1||Level.eggBedTransportVersion455==1)');write(p,s)
edit('M46/Runtime/SpiritRefill439.cs','step=Start("gravity",.62f,"Top-fed Spirit Box lanes")','step=Start("gravity",.62f,Level.eggBedTransportVersion455==1?"Top-fed covered grass lanes":"Top-fed Spirit Box lanes")')
edit('M46/Runtime/BoardPresentation.cs','public bool GuardianRight452,EggScatter453;','public bool GuardianRight452,EggScatter453,EggBedTransport455;')
edit('M46/Runtime/BoardPresentation.cs','SpiritRefill439&&p.Swappable&&active!=null','(SpiritRefill439&&p.Swappable||EggBedTransport455&&(p.Swappable||p.family=="egg"))&&active!=null')
edit('M47/Runtime/GameplayScreen.cs','EggScatter453=(board.Level.globalLevel==41||board.Level.globalLevel==42)&&board.Level.fallingEggs,','EggScatter453=(board.Level.globalLevel==41||board.Level.globalLevel==42||board.Level.globalLevel==43)&&board.Level.fallingEggs,EggBedTransport455=board.Level.eggBedTransportVersion455==1,')
edit('M47/Runtime/ConnectedGrassBed413.cs','level!=null&&(level.globalLevel==37','level!=null&&(level.globalLevel==43&&level.eggBedTransportVersion455==1||level.globalLevel==37')
edit('App/Profile/Runtime/VersionedLevel117.cs','number==42?"HOTR_LegacyLevels454/C01_L042":null','number==42?"HOTR_LegacyLevels454/C01_L042":number==43?"HOTR_LegacyLevels455/C01_L043":null')
edit('App/Profile/Runtime/VersionedLevel117.cs','if(a.globalLevel==42&&b.globalLevel==42)','if(a.globalLevel==43&&b.globalLevel==43){a.eggBedTransportVersion455=b.eggBedTransportVersion455=0;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}\n            if(a.globalLevel==42&&b.globalLevel==42)')
edit('Verification/Editor/VersionedLevel117Verification.cs','new43.initialPowerUps.Length==0&&','new43.initialPowerUps.Length==0&&new43.initialTiles.Length==27&&new43.fallingEggs&&new43.eggBedTransportVersion455==1&&!new43.refillBelowFixedObstacles&&')
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild454.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(ROOT/'Verification/Tools/Review454'/name).replace('454','455').replace('FortyTwo455','FortyThree455').replace('Level42','Level43').replace('Level 42','Level 43').replace('LEVEL42','LEVEL43')
 write(T/name.replace('454','455'),s)
p=T/'BuildDeviceReview.ps1';s=read(p).replace('level=42','level=43').replace('C01_L042','C01_L043').replace('firstCrates=$qualified.firstCrates','firstBeds=$qualified.firstBeds').replace("'Resources\\HOTR_LegacyLevels455'","'Resources\\HOTR_LegacyLevels454','Resources\\HOTR_LegacyLevels455'");write(p,s)
p=T/'RestoreManual.ps1';write(p,read(p).replace('level=42','level=43'))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(453)','@(454)'))
p=T/'RunRegressions.ps1';s=read(p).replace("$From='Level41'","$From='Level42'").replace("@(@{name='Level41'","@(@{name='Level42';method='LevelFortyTwo454Verification';variable='HOTR_REVIEW454_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level41'");write(p,s)
for name in ['AutoMode.txt','ManualMode.txt']:write(OUT/name,'auto' if name.startswith('Auto') else 'manual')
write(OUT/'LegacyHash.json',json.dumps(dict(sha256=sha(old)),indent=2))
print('Prepared scoped Level43 transport and clean opening; priorSHA256',sha(old))
