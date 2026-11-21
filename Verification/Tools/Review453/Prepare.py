from pathlib import Path
import json,hashlib,shutil,uuid
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review453';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert a in s,rel;write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L041.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','App/PreLevel/Runtime/ObstacleIntroductionRules.cs']
assert not (OUT/'SourceBaseline/Receipt.json').exists()
for f in files:
 p=OUT/'SourceBaseline'/f;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/f,p)
write(OUT/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(SRC/f)) for f in files],indent=2))
write(OUT/'Approved40.json',json.dumps(dict(level=40,levelJSONSHA256=sha(SRC/'M47/Data/Levels/C01_L040.json'),apkSHA256=sha(Path('E:/HOTR_BuildTemp/Review452/GoldenHeart_GameplayReview452A.apk'))),indent=2))
old=SRC/'Resources/HOTR_LegacyLevels453/C01_L041.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/'M47/Data/Levels/C01_L041.json',old)
for p,folder in [(old.parent,True),(old,False)]:
 write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
l=json.loads(read(old));rows=[[2,4],[5,1],[4,2],[4,5],[5,5],[5,2],[2,4],[4,5],[4,1]]
l['initialTiles']=[dict(x=7+c,y=8-r,color=color) for r,row in enumerate(rows) for c,color in enumerate(row)]
l.update(revision='Review453 Level41: observed falling eggs, clean reference opening, readable introduction and masked falling shell fragments',fallingEggs=True,refillBelowFixedObstacles=False,formations=[])
l['validation']='Exact native9x9/81-cell mask,18 moves,63 eggs and18 clean colors. Egg gravity enabled; ordinary one-hit adjacency/power contact retained. Exact later RNG,chain andpower birth rules andhuman balance remain unproven.'
l['balancePass']={'status':'IN_REVIEW','scope':'Native and physical Android qualification pending;no difficulty parity claim.'}
write(SRC/'M47/Data/Levels/C01_L041.json',json.dumps(l,indent=2)+'\n')
edit('App/Profile/Runtime/VersionedLevel117.cs','number==40?"HOTR_LegacyLevels452/C01_L040":null','number==40?"HOTR_LegacyLevels452/C01_L040":number==41?"HOTR_LegacyLevels453/C01_L041":null')
edit('App/Profile/Runtime/VersionedLevel117.cs','if(a.globalLevel==40&&b.globalLevel==40)return','if(a.globalLevel==41&&b.globalLevel==41){a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}\n            if(a.globalLevel==40&&b.globalLevel==40)return')
edit('Verification/Editor/VersionedLevel117Verification.cs','new41.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&','new41.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&new41.initialTiles.Length==18&&new41.initialPowerUps.Length==0&&new41.fallingEggs&&!new41.refillBelowFixedObstacles&&')
a='if(card.Family=="cabinet"&&level.cabinetColorVersion==1)'
b='''if(card.Family=="egg"&&level.globalLevel==41&&level.fallingEggs)return new ObstacleIntroductionCard("egg","egg_1",41,
                new[]{"Rainstone Eggs","Huevos de piedra de lluvia","Oeufs de pierre de pluie","Regensteineier","Яйца дождевого камня"},
                new[]{"Match beside an egg or hit it with a power-up to break it. Eggs fall into empty spaces. Clear all the eggs.",
                "Combina junto a un huevo o usa un potenciador para romperlo. Los huevos caen a las casillas vacías. Elimínalos todos.",
                "Alignez des pièces près d'un oeuf ou frappez-le avec un bonus. Les oeufs tombent dans les cases vides. Éliminez-les tous.",
                "Bilde Kombinationen neben einem Ei oder triff es mit Extras. Eier fallen in freie Felder. Entferne alle Eier.",
                "Собирайте комбинации рядом с яйцом или разбивайте его усилителями. Яйца падают в свободные клетки. Уберите все яйца."},7);
            '''+a
edit('App/PreLevel/Runtime/ObstacleIntroductionRules.cs',a,b)
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild452.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(ROOT/'Verification/Tools/Review452'/name).replace('452','453').replace('Forty453','FortyOne453').replace('Level40','Level41').replace('Level 40','Level 41').replace('LEVEL40','LEVEL41')
 write(T/name.replace('452','453'),s)
p=T/'BuildDeviceReview.ps1';s=read(p).replace('level=40','level=41').replace('C01_L040','C01_L041').replace(';firstCrates=$qualified.firstCrates;firstSoil=$qualified.firstSoil',';firstEggs=$qualified.firstEggs').replace("'Resources\\HOTR_LegacyLevels453'","'Resources\\HOTR_LegacyLevels452','Resources\\HOTR_LegacyLevels453'");write(p,s)
p=T/'RestoreManual.ps1';write(p,read(p).replace('level=40','level=41'))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(451)','@(452)'))
p=T/'RunRegressions.ps1';s=read(p).replace("$From='Level39'","$From='Level40'").replace("@(@{name='Level39'","@(@{name='Level40';method='LevelForty452Verification';variable='HOTR_REVIEW452_NATIVE_OUTPUT';report='NativeChecks.json'},@{name='Level39'");write(p,s)
for name in ['AutoMode.txt','ManualMode.txt']:write(OUT/name,'auto' if name.startswith('Auto') else 'manual')
write(OUT/'LegacyHash.json',json.dumps(dict(sha256=sha(old)),indent=2))
print('Prepared Level41;legacySHA256',sha(old))
