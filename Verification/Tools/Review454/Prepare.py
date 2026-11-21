from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review454';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert a in s,rel;write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L042.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M46/Runtime/BoardPresentation.cs','M47/Runtime/GameplayScreen.cs']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for rel in files:
 p=OUT/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/rel,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved41.json',json.dumps(dict(level=41,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L041.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review453/GoldenHeart_GameplayReview453B.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels454/C01_L042.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L042.json',old)
for p,folder in [(old.parent,True),(old,False)]:write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
l=json.loads(read(old));colors=[5,5,1,2,5,5,2,5,2,2]
l.update(revision='Review454 Level42: clean unassisted opening,plain fixed crates,falling eggs andapproved wider shell scatter',initialTiles=[dict(x=4,y=9-r,color=c) for r,c in enumerate(colors)],initialPowerUps=[],fallingEggs=True,anchoredCrates=True,refillBelowFixedObstacles=False,formations=[])
for o in l['obstacles']:
 if o['family']=='crate':o['hp']=1
l['metrics']['damageUnits']=80
l['lesson']='Match in the center lane and use earned power-ups to reach both obstacle banks.'
l['validation']='Exact native clean9x10/90-cell opening:16moves,40 falling eggs,40 one-hit fixed crates and10 ordinary colors. Three owned starting powers from the separate retry are excluded. Native clean first move leaves34/34;later RNG/refill/contact andhuman balance remain unproven.'
l['obstaclePlacement']='Four left egg columns,one ordinary center column,four right plain crate columns.'
l['cellOccupancy']='Full9x10 board;one egg,crate orordinary gem percell.'
l['balancePass']={'status':'IN_REVIEW','scope':'Native/Android qualification pending. Separate assisted retry is not unaided difficulty evidence.'}
write(SRC/'M47/Data/Levels/C01_L042.json',json.dumps(l,indent=2)+'\n')
edit('M47/Runtime/GameplayScreen.cs','EggScatter453=board.Level.globalLevel==41&&board.Level.fallingEggs,','EggScatter453=(board.Level.globalLevel==41||board.Level.globalLevel==42)&&board.Level.fallingEggs,')
anchor='if(GuardianRight452&&goals.Length==3)'
edit('M46/Runtime/BoardPresentation.cs',anchor,'if(EggScatter453&&goals.Length==2&&goals[0].family=="crate"&&goals[1].family=="egg"){var first=goals[0];goals[0]=goals[1];goals[1]=first;}\n            '+anchor)
edit('App/Profile/Runtime/VersionedLevel117.cs','number==41?"HOTR_LegacyLevels453/C01_L041":null','number==41?"HOTR_LegacyLevels453/C01_L041":number==42?"HOTR_LegacyLevels454/C01_L042":null')
anchor='if(a.globalLevel==41&&b.globalLevel==41)'
edit('App/Profile/Runtime/VersionedLevel117.cs',anchor,'if(a.globalLevel==42&&b.globalLevel==42){a.fallingEggs=b.fallingEggs=false;a.anchoredCrates=b.anchoredCrates=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){foreach(var o in l.obstacles)if(o.family=="crate")o.hp=1;var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}\n            '+anchor)
edit('Verification/Editor/VersionedLevel117Verification.cs','new42.initialPowerUps.Length==3&&','new42.initialPowerUps.Length==0&&new42.initialTiles.Length==10&&new42.fallingEggs&&new42.anchoredCrates&&!new42.refillBelowFixedObstacles&&')
edit('Verification/Editor/VersionedLevel117Verification.cs','new42.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==40','new42.obstacles.Count(o=>o.family=="crate"&&o.hp==1)==40')
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild453.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(ROOT/'Verification/Tools/Review453'/name).replace('453','454').replace('FortyOne454','FortyTwo454').replace('Level41','Level42').replace('Level 41','Level 42').replace('LEVEL41','LEVEL42')
 write(T/name.replace('453','454'),s)
p=T/'BuildDeviceReview.ps1';s=read(p).replace('level=41','level=42').replace('C01_L041','C01_L042').replace(';firstEggs=$qualified.firstEggs',';firstEggs=$qualified.firstEggs;firstCrates=$qualified.firstCrates').replace("'Resources\\HOTR_LegacyLevels454'","'Resources\\HOTR_LegacyLevels453','Resources\\HOTR_LegacyLevels454'");write(p,s)
p=T/'RestoreManual.ps1';write(p,read(p).replace('level=41','level=42'))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(452)','@(453)'))
p=T/'RunRegressions.ps1';s=read(p).replace("$From='Level40'","$From='Level41'").replace("@(@{name='Level40'","@(@{name='Level41';method='LevelFortyOne453Verification';variable='HOTR_REVIEW453_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level40'");write(p,s)
for name in ['AutoMode.txt','ManualMode.txt']:write(OUT/name,'auto' if name.startswith('Auto') else 'manual')
write(OUT/'LegacyHash.json',json.dumps(dict(sha256=sha(old)),indent=2))
print('Prepared Level42 clean opening;exact previousSHA256',sha(old))
