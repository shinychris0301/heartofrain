from pathlib import Path
import hashlib,html,json,re
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Verification/Evidence/GoldenHeart/Review446';SRC=ROOT/'Unity/Assets/HeartOfTheRain';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(n,v):(OUT/n).write_text(json.dumps(v,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
native=read(OUT/'NativeChecks.json');build=read(OUT/'BuildA/BuildReceipt.json')
folder='Phone' if (OUT/'Phone/InstalledReceipt.json').exists() and read(OUT/'Phone/InstalledReceipt.json')['apkSHA256']==build['apkSha256'] else 'LDPlayer'
device=read(OUT/folder/'DeviceChecks.json');installed=read(OUT/folder/'InstalledReceipt.json');manual=read(OUT/folder/'ManualChecks.json')
assert native['status']=='PASS_LEVEL34_NATIVE446' and native['engineErrors']==0
assert build['status']=='PASS_ISOLATED_REVIEW446' and build['errors']==build['warnings']==0
assert device['status']=='PASS_LEVEL34_DEVICE446' and device['finalWon'] and device['retryPassed'] and device['legacyResourcePassed']
assert installed['status']=='PASS_MANUAL_INSTALL446' and installed['apkSHA256']==build['apkSha256']
assert manual['actions']==manual['createdPowers']==0 and manual['moves']==26 and manual['soil']==manual['bulbs']==24
assert all(device[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert sha(SRC/'M47/Data/Levels/C01_L033.json')==read(OUT/'Approved33.json')['levelJSONSHA256']
files=['M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/ColoredCabinet431.cs','M46/Runtime/ColoredCabinetPresentation431.cs',
 'M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedSoil443.cs','M47/Runtime/CoveredFloorVisual255.cs','App/Profile/Runtime/VersionedLevel117.cs',
 'M47/Data/Levels/C01_L034.json','Resources/HOTR_LegacyLevels446/C01_L034.json']
files += [p.relative_to(SRC).as_posix() for folderName in ['Review431','Review443'] for p in (SRC/'Gameplay/Art'/folderName).rglob('*') if p.is_file()]
parity=[]
for rel in files:
 a,b=SRC/rel,CLONE/rel;assert b.exists(),rel;x,y=sha(a),sha(b)
 if x==y:parity.append(dict(path=rel,sha256=x,parity='exact bytes'))
 else:
  assert rel.endswith('.meta'),rel
  matched={}
  for f in ['guid','enableMipMap','sRGBTexture','isReadable','filterMode','maxTextureSize','textureType','spriteMode','spritePixelsToUnits','alphaIsTransparency']:
   pattern=r'^\s*'+f+r': (.*)$';left,right=re.findall(pattern,a.read_text(),re.M),re.findall(pattern,b.read_text(),re.M);assert left==right,(rel,f,left,right)
   if left:matched[f]=left
  assert 'guid' in matched
  parity.append(dict(path=rel,sourceSHA256=x,cloneSHA256=y,parity='same GUID and critical imports;Unity-generated metadata differs',matched=matched))
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY446',files=parity))
level=read(SRC/'M47/Data/Levels/C01_L034.json');prior=read(SRC/'Resources/HOTR_LegacyLevels446/C01_L034.json')
fields=sorted(k for k in level.keys()|prior.keys() if level.get(k)!=prior.get(k));assert fields==sorted(['revision','integrationNotes','initialTiles','initialPowerUps','soilClearVersion443','cabinetColorVersion','refillBelowFixedObstacles'])
assert not level['initialPowerUps'] and len(level['initialTiles'])==27 and len(prior['initialPowerUps'])==5
mapping={(t['x'],t['y']):t['color'] for t in level['initialTiles']}
for y,row in zip(range(9,4,-1),read(OUT/'Reference/Colors.json')['rowsTopToBottom']):
 for x,color in enumerate(row):assert mapping[x,y]==color
save('DataDiff.json',dict(status='PASS_LEVEL34_DATA_DIFF446',changedFields=fields,priorSHA256=sha(SRC/'Resources/HOTR_LegacyLevels446/C01_L034.json'),currentSHA256=sha(SRC/'M47/Data/Levels/C01_L034.json'),
 unchanged=dict(columns=9,rows=10,activeCells=75,moves=26,crates=24,cabinets=6,lights=24,soil=24,seed=58334),nativeColorsMapped=20,extraFeedColorsRetained=7,removedStarters=5,savedPredecessorRetained=True))
regressions=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 d=read(p)
 if isinstance(d,dict) and 'status' in d:
  assert d['status'].startswith('PASS_') and not d.get('error'),p
  c=d.get('checks');regressions.append(dict(file=p.relative_to(OUT).as_posix(),status=d['status'],checks=len(c) if isinstance(c,list) else c))
assert len(regressions)==18
limits=['The approved nine-column/75-cell adaptation differs from the native eight-column/68-cell mask. Seven additional feed cells and their colors are retained.',
 'Native checkpoints show soil after all crates disappear and later beneath the cabinet bank;exact original concealed-cell attribution is not fully isolated.',
 'Reference clear used five SkyDrop powers;local opening has none. Exact later native RNG/refill and human difficulty are unverified.',
 'Outside-board rejection and first ordinary swipe were Android OS inputs;remaining18 actions use normal-speed GameplayScreen handlers. This is not wholly manual play.',
 'Main-app settlement,celebration,ads,payments and hosted catalog deployment are outside this separate preview. Earlier Review426 tutorial gaps remain open.']
if folder!='Phone':limits.insert(0,'Physical-phone testing is pending;this report certifies LDPlayer only.')
summary=dict(status='PASS_LEVEL34_REVIEW446A_READY_FOR_OWNER',date='2026-11-18',level=34,ownerApprovedThrough=33,deviceFolder=folder,
 changes=['Mapped20 pre-event colors and retained7 approved feed cells;removed5 unearned starters.','Enabled approved six-cabinet four-color rendering and matching-color contact rules.',
 'Soil remains protected beneath the four-cell cabinets and clears after their complete0.8second fade.','Approved connected brown soil/icon and top-edge-only refill enabled.',
 'Exact previous cabinet,starter,refill and soil rules/checkpoints remain recoverable by source hash.'],
 native=native,device=device,installed=installed,build=build,regressions=regressions,
 fullClear=dict(actions=19,movesLeft=7,crates=24,lights=24,cabinets=6,soil=24,matchCreatedPowers=26),
 mainInstalledAppTouched=False,hostedCatalogDeployed=False,level35Started=False,apk='E:/HOTR_BuildTemp/Review446/GoldenHeart_GameplayReview446A.apk',limitations=limits)
save('Findings.json',summary)
figures=[('Reference before SkyDrop','Reference/BeforeBonus.png'),('Reference:crates removed,soil still24','Reference/CratesGone.png'),('Reference:exposed lower soil bank','Reference/ExposedSoil.png'),
 ('Installed clean opening',folder+'/OpeningSoil.png'),('Open cabinets with four colors',folder+'/OpenCabinets.png'),('Matching colored lights fly to header',folder+'/ColoredLightFlights.png'),
 ('Cabinet retirement and exposed soil',folder+'/CabinetRetirement.png'),('Top-fed refill',folder+'/TopFedSoilFill.png'),('Falling soil crumbs',folder+'/MovingSoilCrumbs.png'),('Full clear',folder+'/Final.png'),('Fresh manual preview',folder+'/ManualOpening.png')]
cards=''.join('<figure><figcaption>'+html.escape(t)+'</figcaption><a href="'+p+'"><img loading="lazy" src="'+p+'"></a></figure>' for t,p in figures)
links=[('Findings.json','Findings'),('NativeChecks.json','Native checks'),(folder+'/DeviceChecks.json','Android audit'),(folder+'/InstalledReceipt.json','Installed APK'),('SourceCloneParity.json','Source parity'),('Reference/Observations.json','Reference analysis'),('DataDiff.json','Data diff')]
label='physical realme' if folder=='Phone' else 'LDPlayer'
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level34 cabinets and soil - Review446 A</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98;margin-right:14px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page+='<h1>Level34:crates,colored cabinets and soil</h1><p class="note">Level33 is approved. Level34 now uses verified pre-event colors,no unearned starters,matching-color cabinets and contact-timed connected soil. The approved notched nine-column layout and26 moves are retained.</p>'
page+='<p>Goals:24 crates,24 lights and24 concealed soil cells. Six2x2 cabinets open to four colored lights. A matching tile color collects its own light;repeated exhausted colors do not collect another. Soil stays protected under the cabinet and waits for its full fade before disappearing.</p>'
page+=f'<p>Native Unity2022:{native["checks"]} assertions /{native["gpuSamples"]} GPU renders;18 targeted regressions passed. {label}:{device["frames"]} audited frames. Checked clear:19 actions /7 moves left,then retry;all24 crates/lights/soil andsix cabinet openings/retirements settle once. Zero audited runtime,Hud,terrain,material,text or bounds faults. Packaged legacy resource hash verified. Android errors0/warnings0.</p>'
page+='<p>'+''.join('<a href="'+p+'">'+html.escape(t)+'</a>' for p,t in links)+'</p><section>'+cards+'</section><h2>'+label+' gameplay capture</h2><video controls preload="metadata" src="'+folder+'/CabinetSoilGameplay.mp4" poster="'+folder+'/OpeningSoil.png"></video><h2>Scope and limits</h2><ul>'+''.join('<li>'+html.escape(s)+'</li>' for s in limits)+'</ul><p>Separate package com.heartoftherain.review446. Fresh manual opening:26 moves,24 of each goal,zero powers,stock3,no automatic play or timeout. Main app/profile/catalog untouched. Level35 not started.</p></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=f'''# Level34 colored cabinets and concealed soil review

18 November2026. Owner approved Level33 Review445 A and authorized Level34. Final A: **IN_REVIEW on {label}**. Main app/profile,hosted catalog and release unchanged. Level35 not started.

Reference34 has8 columns/10 rows/68 cells,26 moves,24 single-layer crates,six2x2 cabinets,24 lights and24 hidden soil. Clean encoded52.8s frame in the second entry segment supplies all20 ordinary colors before five SkyDrop bodies arrive. The app retains its approved9x10/75-cell adaptation:seven extra feed cells,existing obstacle anchors,26 moves and seed58334. Removed all five event starters;normal match-created powers remain. Exposed later lower soil supports the cabinet-bank placement;exact original initial hidden-cell attribution remains unproven.

Enabled approved cabinetColorVersion1,centered2x2 closed/open frames,four separate colored lights and matching-color contacts. Opening reveals four lights without granting one;only a remaining matching color can collect its light. Direct tools keep their approved fallback. New soilClearVersion443=1 enables connected brown soil/icon,contact-timed clears and falling crumbs. Soil under an intact cabinet remains protected;all four cells wait for that cabinet's complete0.8second fade before their visible clear. A1e-5 timing tolerance accounts for floating-point rebasing in verification. New34 uses top-edge-only refill. Earlier rules are unchanged.

Exact predecessor JSON/rules and checkpoint2 retained under HOTR_LegacyLevels446;new color-mask checkpoint8 restores correctly. Old five powers,fixed-order cabinets,refill and soil remain recoverable by exact source hash;older348 recovery remains. Approved33 JSON is hash-identical. No new tutorial is invented for already-known families.

Native Unity2022.3.62f3:7863 assertions/3 GPU renders,zero engine errors. Verified every authored opening color,geometry,inventory,no starters,first ordinary three-crate match,independent color masks,duplicate/exhausted-color rejection,four-cell soil protection,retirement timing,checkpoint/RNG restoration,legacy recovery,closed/open/depleted art,both playback compilers,goal ordering,top-edge births and full clear. Route:19 actions/7 left,24 crates,24 lights,six openings/six retirements,24 soil,26 earned powers and421 top births. Eighteen regressions pass:33,32,31,30,29,28,24,22,12,13,14,27,Ram model/tutorial,SavedDefinitions,Introductions,Legacy33 and Legacy34.

Final A Android uses the established qualified Unity6 clone,zero errors/warnings. Runtime,data and image source/clone bytes match;Unity-generated metadata retains GUIDs and critical imports. Production build guards/settings restore by exact hash. All project/build/cache/log/APK work stays on E:.

{label}: {device['frames']} audited frames;actual OS outside-mask tap and first ordinary swipe,remaining18 actions through normal-speed GameplayScreen handlers. Open/color/flight/retirement/refill/soil phases,full clear and retry passed. Zero audited runtime,exceptions,Hud,terrain,material,text or bounds faults. Packaged legacy definition hash and final installed APK hash verified. Fresh manual34:26 moves,24 lights/crates/soil,six closed cabinets,zero powers/accepted inputs,tools3,no auto-play or timeout. Main app/profile untouched.

Limits:nine-column adaptation differs from native mask. Native clear took25 actions/1 left with five event powers;no human difficulty or exact later RNG/refill claim. Original concealed soil mapping is not fully isolated. Main-app settlement,celebrations,ads,payments and hosted rollout were not tested. Earlier Review426 tutorial gaps remain open.

Changed source:Level34 JSON;BoardModel scoped cabinet/soil guards and four-cell retirement timing;VersionedLevel117 and fixture;new LevelThirtyFour446Verification;exact prior JSON/meta. Approved artwork/GUIDs reused. Tools:Verification/Tools/Review446.

APK:E:/HOTR_BuildTemp/Review446/GoldenHeart_GameplayReview446A.apk. Package:com.heartoftherain.review446. SHA-256:{build['apkSha256']}.

Evidence:Verification/Evidence/GoldenHeart/Review446/Comparison.html,Findings.json,NativeChecks.json,{folder}/DeviceChecks.json,{folder}/InstalledReceipt.json,SourceCloneParity.json,DataDiff.json and Reference/Observations.json.
'''
(ROOT/'Codex_Handoff/Documentation/446_LEVEL34_COLORED_CABINETS_AND_CONCEALED_SOIL_REVIEW.md').write_text(doc,encoding='utf-8')
update=f'18 November review446 LEVEL34: Owner approved33 Review445 A. Preserved approved9x10/75 cells,26 moves,24 crates,six2x2 cabinets,24 lights/24 soil and seed58334. Mapped20 native pre-event colors,retained7 feed colors,removed5 starters. Approved color-selective cabinet rendering/rules and connected brown soil enabled. Protected soil waits for complete0.8s cabinet retirement;top-edge-only refill. Exact prior model/checkpoints retained. Native7863/3 GPU;18 regressions pass;approved33 JSON unchanged. Final A Android errors0/warnings0. {label}:{device["frames"]} audited frames,checked clear19/7 left and retry;zero audited runtime/render/Hud/text faults. Packaged legacy resource and installed hash verified;fresh manual34 ready. Main app/profile/catalog untouched. Native8-column mask,exact hidden soil mapping,later RNG/human balance/main-app integration and Review426 tutorial gaps remain open. Level34 IN_REVIEW;35 not started. See446_LEVEL34_COLORED_CABINETS_AND_CONCEALED_SOIL_REVIEW.md and Verification/Evidence/GoldenHeart/Review446/Comparison.html.'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;t=p.read_text(encoding='utf-8-sig');t=re.sub(r'\n18 November review446 LEVEL34:.*?\n','\n',t);first,rest=t.split('\n',1);p.write_text(first+'\n\n'+update+'\n'+rest,encoding='utf-8')
p=ROOT/'Codex_Handoff/Documentation/445_LEVEL33_SPIRIT_CONTACTS_AND_PROTECTED_SOIL_REVIEW.md';t=p.read_text(encoding='utf-8-sig');approval='18 November2026 follow-up:owner approved final Level33 Review445 A and authorized Level34. Frozen definition/APK hashes are in Review446/Approved33.json;Level33 JSON remains unchanged.'
if approval not in t:p.write_text(t.rstrip()+'\n\n'+approval+'\n',encoding='utf-8')
print('PASS: Level34 findings,parity,reference mapping and current documentation written for '+label+'.')
