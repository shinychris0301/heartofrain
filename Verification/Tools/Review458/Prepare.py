from pathlib import Path
import json,hashlib,shutil,uuid
R=Path(__file__).resolve().parents[3];S=R/'Unity/Assets/HeartOfTheRain';O=R/'Verification/Evidence/GoldenHeart/Review458';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def edit(rel,a,b):
 p=S/rel;s=read(p);assert s.count(a)==1,(rel,a);write(p,s.replace(a,b))
files=['M47/Data/Levels/C01_L045.json','App/Profile/Runtime/VersionedLevel117.cs','Verification/Editor/VersionedLevel117Verification.cs','M46/Runtime/BoardModel.cs','M47/Runtime/GameplayScreen.cs']
assert not (O/'SourceBaseline/Receipt.json').exists()
for rel in files:
 p=O/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(S/rel,p)
write(O/'SourceBaseline/Receipt.json',json.dumps([dict(path=f,sha256=sha(S/f)) for f in files],indent=2))
write(O/'Approved44.json',json.dumps(dict(level=44,levelJSONSHA256=sha(S/'M47/Data/Levels/C01_L044.json')),indent=2))
old=S/'Resources/HOTR_LegacyLevels458/C01_L045.json';old.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(S/'M47/Data/Levels/C01_L045.json',old)
def meta(p,folder=False):write(Path(str(p)+'.meta'),'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\nDefaultImporter:\n' if folder else 'TextScriptImporter:\n')+'  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
meta(old.parent,True);meta(old)
l=json.loads(read(old));removed=[c for c in l['activeCells'] if c['x']==8];assert sorted(c['y'] for c in removed)==[9,10]
l['columns']=8
for name in ['activeCells','initialTiles','coveredFloorCells','spawnPoints']:l[name]=[c for c in l[name] if c['x']<8]
assert len(l['activeCells'])==83 and len(l['initialTiles'])==14 and len(l['coveredFloorCells'])==2
l['revision']='Review458 Level45: remove the two extra upper-right cells; native83-cell mask'
l['validation']='Native8-column/11-row83-cell mask,20 moves,63 eggs,two rightward seals,81 uncovered floor targets. Fourteen clean corridor colors;two empty bottom purple seeds. Five native event powers excluded. Exact later refill andhuman balance remain unproven.'
l['balancePass']={'status':'IN_REVIEW','scope':'Geometry corrected to the reference; automated/native/device qualification is reported separately from human difficulty.'}
write(S/'M47/Data/Levels/C01_L045.json',json.dumps(l,indent=2)+'\n')
p=S/'M46/Runtime/BoardModel.cs';s=read(p);a='level.floorTransportVersion==3&&!level.refillBelowFixedObstacles&&level.columns==9&&level.rows==11&&level.activeCells.Length==85';b='level.floorTransportVersion==3&&!level.refillBelowFixedObstacles&&level.rows==11&&(level.columns==9&&level.activeCells.Length==85||level.columns==8&&level.activeCells.Length==83)';assert s.count(a)==2;s=s.replace(a,b);write(p,s)
edit('M47/Runtime/GameplayScreen.cs','bool eggLaserFloorBoard=levelIndex==44&&board.Level.columns==9&&board.Level.rows==11&&\n                board.Level.activeCells.Length==85','bool eggLaserFloorBoard=levelIndex==44&&board.Level.rows==11&&\n                (board.Level.columns==9&&board.Level.activeCells.Length==85||board.Level.columns==8&&board.Level.activeCells.Length==83)')
edit('App/Profile/Runtime/VersionedLevel117.cs','if(number==27){foreach(var name','if(number==45){foreach(var name in new[]{"HOTR_LegacyLevels458/C01_L045","HOTR_LegacyLevels457/C01_L045"}){var saved=Resources.Load<TextAsset>(name);if(saved&&ProfileJson.Hash(saved.text)==config)return saved;}return null;}if(number==27){foreach(var name')
edit('App/Profile/Runtime/VersionedLevel117.cs','if(floorPrior){if(!SamePaletteGeometry402(current,floorPrior))','if(floorPrior){\n                // Archived Level45 definitions generate their own floor surface and mask\n                // from their exact resolved geometry; they do not reuse the current PNG.\n                if(number==45){var saved=JsonUtility.FromJson<LevelData>(floorPrior.text);if(saved.columns==9&&saved.rows==11&&saved.activeCells.Length==85&&saved.goals.Any(g=>g.family=="floor"&&g.count==81))return null;}\n                if(!SamePaletteGeometry402(current,floorPrior))')
edit('Verification/Editor/VersionedLevel117Verification.cs','new45.columns==9&&new45.rows==11&&new45.activeCells.Length==85','new45.columns==8&&new45.rows==11&&new45.activeCells.Length==83')
edit('Verification/Editor/VersionedLevel117Verification.cs','new45.initialPowerUps.Length==0&&new45.initialTiles.Length==16','new45.initialPowerUps.Length==0&&new45.initialTiles.Length==14&&new45.coveredFloorCells.Length==2')
# Keep all earlier reports and their85-cell verification source intact.
for name in ['BuildDeviceReview.ps1','CampaignDeviceBuild457.cs','InstallAuto.ps1','CollectDevice.ps1','RestoreManual.ps1','CleanupPriorQA.ps1','RunNative.ps1','RunRegressions.ps1']:
 s=read(R/'Verification/Tools/Review457'/name).replace('457','458');write(T/name.replace('457','458'),s)
p=T/'BuildDeviceReview.ps1';write(p,read(p).replace("'Resources\\HOTR_LegacyLevels458'","'Resources\\HOTR_LegacyLevels457','Resources\\HOTR_LegacyLevels458'"))
p=T/'CleanupPriorQA.ps1';write(p,read(p).replace('@(456)','@(457)').replace("('Approved'+($review-412)+'Archived.json')","('SupersededLevel45Review'+$review+'Archived.json')"))
for name in ['AutoMode.txt','ManualMode.txt']:write(O/name,'auto' if name.startswith('Auto') else 'manual')
# New native fixture binds the corrected board and independently recovers both predecessors.
s=read(S/'Verification/Editor/LevelFortyFive457Verification.cs').replace('457','458')
s=s.replace('columns=9,rows=11','columns=8,rows=11').replace('b.Pieces.Count==83','b.Pieces.Count==81').replace('b.CoveredFloor.Count==4','b.CoveredFloor.Count==2').replace('b.Pieces.Count==85','b.Pieces.Count==83').replace('b.CoveredFloor.Count==85','b.CoveredFloor.Count==83').replace('l.columns==9','l.columns==8').replace('b.Active.Count==85','b.Active.Count==83').replace('l.initialTiles.Length==16','l.initialTiles.Length==14').replace('floor.ActiveCellCount==4&&floor.Mesh.vertexCount==16','floor.ActiveCellCount==2&&floor.Mesh.vertexCount==8')
s=s.replace('Math.Abs(d.x-4.25f)','Math.Abs(d.x-3.75f)').replace('Math.Abs(d.sx-8.5f)','Math.Abs(d.sx-7.5f)').replace('d.x-4,d.y-5','d.x-3.5f,d.y-5')
s=s.replace('Two native bottom seeds start empty;two added top seeds remain covered and populated','Only the two native bottom seeds remain;both start empty').replace('four connected purple seeds','two connected purple seeds').replace('Approved85-cell adaptation','Exact native83-cell mask').replace('All14 native corridor colors andtwo retained adaptation colors','All14 native corridor colors').replace('in the85-cell','in the83-cell')
a='Need(old.initialPowerUps.Length==5&&!old.fallingEggs&&!old.laserPowerBarriers&&old.guardianSealVersion442==0&&old.floorTransportVersion==0&&old.refillBelowFixedObstacles,"Exact prior starters,fixed eggs,inert wards and old floor/refill rules recover");'
b='Need(old.columns==9&&old.activeCells.Length==85&&old.initialTiles.Length==16&&old.initialPowerUps.Length==0&&old.fallingEggs&&old.laserPowerBarriers&&old.guardianSealVersion442==1&&old.floorTransportVersion==3,"Exact previous85-cell revision recovers without migrating its checkpoint");'
assert a in s;s=s.replace(a,b)
s=s.replace('"The existing85-cell mask is preserved"','"Archived85-cell floor uses its own generated surface andmask"')
anchor='var older=Resources.Load<TextAsset>("HOTR_LegacyLevels361/C01_L045");'
addition='var original=Resources.Load<TextAsset>("HOTR_LegacyLevels457/C01_L045");var oldOriginal=VersionedLevel117.Resolve(assets,45,ProfileJson.Hash(original.text));Need(oldOriginal.initialPowerUps.Length==5&&!oldOriginal.fallingEggs&&oldOriginal.columns==9&&oldOriginal.activeCells.Length==85&&VersionedLevel117.ResolveGraphics(assets,45,ProfileJson.Hash(original.text))==null,"Original five-starter85-cell revision retains its generated geometry");CP(new BoardModel(oldOriginal));'
assert anchor in s;s=s.replace(anchor,addition+anchor)
write(S/'Verification/Editor/LevelFortyFive458Verification.cs',s);meta(S/'Verification/Editor/LevelFortyFive458Verification.cs')
# Same phone package behavior andnormal-speed route, using the corrected14-gem/81-body opening.
s=read(R/'Verification/Tools/Review457/FourTileDeviceReview457.cs').replace('457','458').replace('<=85','<=83').replace('the85-cell','the83-cell').replace('initialTiles.Length==16','initialTiles.Length==14').replace('game.Model.CoveredFloor.Count==85','game.Model.CoveredFloor.Count==83').replace('game.Model.Pieces.Count==83','game.Model.Pieces.Count==81').replace('game.Model.CoveredFloor.Count==4','game.Model.CoveredFloor.Count==2').replace('2-seal/4-covered-cell','2-seal/2-covered-cell')
s=s.replace('Math.Abs(p.x)>4.501f','Math.Abs(p.x)>4.001f').replace('e73503e407e804b7446b0b305ead4553a6eb67cbb10a60aa0e7406065ad20674',sha(old)).replace('Point(0,10)','Point(0,10)')
write(T/'FourTileDeviceReview458.cs',s)
write(O/'GeometryDiff.json',json.dumps(dict(removedCells=removed,columnsBefore=9,columnsAfter=8,activeBefore=85,activeAfter=83,coveredBefore=4,coveredAfter=2,goalsUnchanged=True,obstacleAnchorsUnchanged=True,sourceBeforeSHA256=sha(old)),indent=2))
print('Removed exactly the two upper-right cells andtheir dependent spawn/tile/floor entries; retained20 moves and63/2/81 goals.')
