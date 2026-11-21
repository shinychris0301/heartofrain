from pathlib import Path
import hashlib,html,json,re
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Verification/Evidence/GoldenHeart/Review445'
SRC=ROOT/'Unity/Assets/HeartOfTheRain'
CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(n,v):(OUT/n).write_text(json.dumps(v,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
native=read(OUT/'NativeChecks.json');build=read(OUT/'BuildA/BuildReceipt.json')
folder='Phone' if (OUT/'Phone/InstalledReceipt.json').exists() and read(OUT/'Phone/InstalledReceipt.json')['apkSHA256']==build['apkSha256'] else 'LDPlayer'
device=read(OUT/folder/'DeviceChecks.json');installed=read(OUT/folder/'InstalledReceipt.json');manual=read(OUT/folder/'ManualChecks.json')
assert native['status']=='PASS_LEVEL33_NATIVE445' and native['engineErrors']==0
assert build['status']=='PASS_ISOLATED_REVIEW445' and build['errors']==build['warnings']==0
assert device['status']=='PASS_LEVEL33_DEVICE445' and device['finalWon'] and device['retryPassed'] and device['legacyResourcePassed']
assert installed['status']=='PASS_MANUAL_INSTALL445' and installed['apkSHA256']==build['apkSha256']
assert manual['actions']==manual['createdPowers']==0 and manual['moves']==20 and manual['soil']==45 and manual['ghosts']==100
assert all(device[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert sha(SRC/'M47/Data/Levels/C01_L032.json')==read(OUT/'Approved32.json')['levelJSONSHA256']
files=['M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/SoilPresentation443.cs','M48/Runtime/AdvancedObstacleRulesPure.cs',
 'M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedSoil443.cs','M47/Runtime/CoveredFloorVisual255.cs','App/Profile/Runtime/VersionedLevel117.cs',
 'M47/Data/Levels/C01_L033.json','Resources/HOTR_LegacyLevels445/C01_L033.json']
files += [p.relative_to(SRC).as_posix() for p in (SRC/'Gameplay/Art/Review443').rglob('*') if p.is_file()]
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
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY445',files=parity))
level=read(SRC/'M47/Data/Levels/C01_L033.json');prior=read(SRC/'Resources/HOTR_LegacyLevels445/C01_L033.json')
fields=sorted(k for k in level.keys()|prior.keys() if level.get(k)!=prior.get(k))
assert fields==sorted(['revision','integrationNotes','initialTiles','initialPowerUps','soilClearVersion443','ghostReleaseLimitPerTurn','refillBelowFixedObstacles'])
assert not level['initialPowerUps'] and len(level['initialTiles'])==45 and len(prior['initialPowerUps'])==6
mapping={(t['x'],t['y']):t['color'] for t in level['initialTiles']}
for y,row in zip(range(9,-1,-1),read(OUT/'Reference/Colors.json')['rowsTopToBottom']):
 for x,color in enumerate(row):assert mapping.get((x,y))==color
save('DataDiff.json',dict(status='PASS_LEVEL33_DATA_DIFF445',changedFields=fields,priorSHA256=sha(SRC/'Resources/HOTR_LegacyLevels445/C01_L033.json'),
 currentSHA256=sha(SRC/'M47/Data/Levels/C01_L033.json'),unchanged=dict(columns=9,rows=10,activeCells=90,moves=20,spiritBoxes=45,spirits=100,soil=45,seed=58333),
 verifiedOrdinaryOpeningColors=45,removedStarters=6,contacts='Per distinct activation/box;no invented ten-per-command ceiling',savedAttemptPredecessorRetained=True))
regressions=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 d=read(p)
 if isinstance(d,dict) and 'status' in d:
  assert d['status'].startswith('PASS_') and not d.get('error'),p
  c=d.get('checks');regressions.append(dict(file=p.relative_to(OUT).as_posix(),status=d['status'],checks=len(c) if isinstance(c,list) else c))
assert len(regressions)==16
limits=['Reference clear used five SkyDrop powers and a later TNT. The clean local opening has none;exact native RNG,refill and later targeting are unverified.',
 'The checked clear uses an actual Android outside-board tap and first ordinary swipe;remaining14 actions use normal-speed GameplayScreen handlers. This is not wholly manual or human difficulty certification.',
 'Reference56-to31 disproves the old ten-release ceiling;it does not establish every possible native contact/targeting rule.',
 'The separate preview does not certify main-app profile settlement,celebration,ads,payments or hosted catalog deployment. Earlier Review426 tutorial gaps remain open.']
if folder!='Phone':limits.insert(0,'Physical-phone testing remains pending;this report certifies LDPlayer only.')
summary=dict(status='PASS_LEVEL33_REVIEW445A_READY_FOR_OWNER',date='2026-11-18',level=33,ownerApprovedThrough=32,
 rootCauses=['The old ten-release cap was inferred from one move;native move10 shows at least25 releases.','Five event Seekers and a later TNT were copied into a clean opening with45 ordinary tiles.',
 'Older soil presentation was untimed and used per-cell graphics;the ten-row texture mapping needed its bottom origin corrected.'],
 changes=['Removed all six unearned starters;verified every pre-event ordinary color.','Distinct valid contacts release spirits;duplicate activation/box contacts remain deduplicated.',
 'The entire45-box bank remains until the100-spirit quota reaches zero;soil is protected until its retirement beat.',
 'Approved closed/open chest,rising-spirit and connected brown soil visuals retained;Soil and Spirit counters match reference order.',
 'Refill births occur only above the authored top edge. Exact previous rules/config/checkpoints retained.'],
 native=native,device=device,installed=installed,build=build,deviceFolder=folder,regressions=regressions,
 fullClear=dict(actions=15,movesLeft=5,spirits=100,retired=45,soil=45,matchCreatedPowers=36),
 mainInstalledAppTouched=False,hostedCatalogDeployed=False,level34Started=False,apk='E:/HOTR_BuildTemp/Review445/GoldenHeart_GameplayReview445A.apk',limitations=limits)
save('Findings.json',summary)
figures=[('Reference:45 ordinary tiles before event powers','Reference/Entry21.png'),('Reference:five Seekers and later TNT','Reference/OpeningWithAids.png'),
 ('Reference:56 spirits /11 moves','Reference/BeforeUncappedContact.png'),('Reference:31 spirits /10 moves','Reference/AfterUncappedContact.png'),
 ('Installed clean opening',folder+'/OpeningSoil.png'),('Chest opens on contact',folder+'/SpiritBoxOpen.png'),('Spirits rise toward the counter',folder+'/RisingSpirits.png'),
 ('Shared bank retires at zero',folder+'/SharedBankRetirement.png'),('Top-fed refill into exposed soil',folder+'/TopFedSoilFill.png'),('Falling soil crumbs',folder+'/MovingSoilCrumbs.png'),
 ('Full clear',folder+'/Final.png'),('Fresh manual preview',folder+'/ManualOpening.png')]
cards=''.join('<figure><figcaption>'+html.escape(t)+'</figcaption><a href="'+p+'"><img loading="lazy" src="'+p+'"></a></figure>' for t,p in figures)
links=[('Findings.json','Findings'),('NativeChecks.json','Native checks'),(folder+'/DeviceChecks.json','Android audit'),(folder+'/InstalledReceipt.json','Installed APK'),
 ('SourceCloneParity.json','Source parity'),('Reference/Observations.json','Reference analysis'),('DataDiff.json','Data diff')]
label='physical realme' if folder=='Phone' else 'LDPlayer'
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level33 Spirit Boxes - Review445 A</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98;margin-right:14px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page+='<h1>Level33: Spirit Boxes over protected soil</h1><p class="note">Level32 is approved. Level33 now uses all45 verified pre-event ordinary colors,no unearned powers,and distinct contact-driven spirit releases. Native footage disproves the old ten-release cap.</p>'
page+='<p>Exact native geometry retained:9 columns x10 rows,90 cells,20 moves,45 boxes,100 spirits and45 soil. Boxes remain while spirits are collected;their bank retires together at zero. Soil cannot disappear through an intact chest and waits for its retirement animation. Approved Murom chest and rising-spirit art is retained.</p>'
page+=f'<p>Native Unity2022:{native["checks"]} assertions /{native["gpuSamples"]} GPU renders;16 targeted regressions pass. {label}:{device["frames"]} audited frames,{device["spiritFrames"]} rising-spirit frames. Full clear:15 actions /5 moves left,then retry. All100 spirits,45 boxes and45 soil settle once. Zero audited runtime,Hud,terrain,material,text or bounds faults. Installed legacy resource hash verified. Android errors0/warnings0.</p>'
page+='<p>'+''.join('<a href="'+p+'">'+html.escape(t)+'</a>' for p,t in links)+'</p><section>'+cards+'</section>'
page+='<h2>'+label+' gameplay capture</h2><video controls preload="metadata" src="'+folder+'/SpiritSoilGameplay.mp4" poster="'+folder+'/OpeningSoil.png"></video><h2>Scope and limits</h2><ul>'+''.join('<li>'+html.escape(s)+'</li>' for s in limits)+'</ul><p>Separate package com.heartoftherain.review445. Fresh manual opening has20 moves,100 spirits,45 soil,45 boxes,zero powers,stock3,no automatic play or timeout. Main app/profile/catalog untouched. Level34 not started.</p></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=f'''# Level33 Spirit Boxes and protected soil review

18 November2026. Owner approved Level32 Review444 B and authorized Level33. Final A is **IN_REVIEW on {label}**. Main app/profile,hosted catalog and release unchanged;Level34 not started.

Retained exact9x10/90-cell mask,20 moves,45 triangular emitters,100-spirit/45-soil targets and seed58333. Clean encoded21s entry frame shows45 ordinary tiles,including the positions later occupied by five SkyDrop Seekers and a TNT. All45 colors mapped;all six unearned starters removed. Native aided clear took18 actions/2 left. The local15-action/5-left checked route is not a human difficulty comparison.

The older ten-release cap was based on a single first move. Direct native sources show56 remaining at11 moves and31 at10 moves:at least25 spirits in one action,disproving that cap. New Level33 uses ghostReleaseLimitPerTurn=-1 and soilClearVersion443=1. Valid distinct activation/box contacts release spirits;duplicate contacts are still deduplicated. The bank stays intact until the100-spirit quota reaches zero,then all45 boxes retire together. Soil remains protected under an intact body;its visual clear is deferred until that cell's retirement time. Model state owns all mutations. New33 births come only from the authored top edge. Geometry has no separated lower gem segment requiring internal refill.

Approved closed/open Murom chests,rising spirit and retirement effects are reused. Connected brown soil/icon uses the approved31 art. Shader bottom-origin mapping now supports ten rows without clamping the bottom half-cell;9-row mapping is unchanged. Header displays Spirit then Soil. No repeated first-encounter tutorial is invented for already-known families.

Exact predecessor JSON/rules/checkpoint2 retained under HOTR_LegacyLevels445. The old ten-cap,six starters,refill and graphics remain recoverable by hash;older345 recovery is preserved. Approved32 JSON is unchanged. The legacy345 verification fixture's stale four-argument reflection call was updated to the current six-argument method signature;its previous candidate still passes with75 checks.

Native Unity2022.3.62f3:8071 assertions/3 GPU renders,zero native errors. Verified all45 colors,no starting powers,triangular inventory,25 contacts beyond the old cap,duplicate suppression,100-spirit final retirement,protected/deferred terrain,tool stock/move accounting,checkpoint/RNG restore,legacy recovery,visible chest/open/rising art,both playback compilers,goal timing/order,top-edge spawning and full clear. Checked route:15 actions/5 left,100 spirits,45 retirements,45 soil,36 normally-created powers,650 top births,max27 spirits in one turn. Sixteen regressions pass:32,31,30,29,28,24,22,12,13,14,27,Ram model,Ram tutorial,SavedDefinitions,Introductions and Legacy33.

Final A Android uses the established qualified Unity6 clone,zero errors/warnings. Source/runtime/data/PNG bytes match;Unity-generated metadata differences retain GUIDs and critical import settings. Production guards/settings restore by exact hash. Project/build/cache/log/APK work remains on E:.

{label} verification:{device['frames']} audited frames,{device['spiritFrames']} rising-spirit frames,{device['openFrames']} open-chest frames,{device['retirementFrames']} retirement frames,{device['crumbFrames']} crumb frames. Actual OS outside-board tap and first ordinary swipe;remaining14 inputs use normal-speed checked GameplayScreen handlers. Full clear/retry,all required visual phases,packaged predecessor resource hash and zero audited runtime/errors/exceptions,Hud,terrain,material,text or bounds faults. Final installed hash verified. Fresh manual33:20 moves,100 spirits,45 soil/boxes,zero powers/accepted actions,tools3,no automatic play or timeout. Emulator QA444 archived/removed after qualification. Main game/profile untouched.

Limits:exact native RNG/refill/targeting and human balance remain unverified. Greater-than-ten proof does not define every native contact rule. Main-app settlement,celebration,ads,payments and hosted deployment are outside this separate preview. Earlier Review426 tutorial gaps remain open.

Changed source:Level33 JSON;BoardModel scoped guard/cap/terrain timing;BoardPresentation goal ordering;VersionedLevel117 and fixtures;ConnectedSoil443 shader mapping;new LevelThirtyThree445Verification and exact predecessor JSON/meta. Existing art/GUIDs retained. Tools:Verification/Tools/Review445.

APK:E:/HOTR_BuildTemp/Review445/GoldenHeart_GameplayReview445A.apk. Package:com.heartoftherain.review445. SHA-256:{build['apkSha256']}.

Evidence:Verification/Evidence/GoldenHeart/Review445/Comparison.html,Findings.json,NativeChecks.json,{folder}/DeviceChecks.json,{folder}/InstalledReceipt.json,SourceCloneParity.json,DataDiff.json,Reference/Observations.json and Reference/Receipt.json.
'''
(ROOT/'Codex_Handoff/Documentation/445_LEVEL33_SPIRIT_CONTACTS_AND_PROTECTED_SOIL_REVIEW.md').write_text(doc,encoding='utf-8')
update=f'18 November review445 LEVEL33: Owner approved32 Review444 B. Exact9x10/90 cells,20 moves,45 triangular Spirit Boxes,100 spirits/45 protected soil and seed58333 retained. All45 pre-event colors mapped;six unearned powers removed. Native56to31 in one move disproves ten-release cap;new33 distinct contacts are uncapped but deduplicated. Bank retires at zero;soil waits for its box retirement. Approved chest/open/rising art and connected brown soil reused;top-edge refill only. Exact prior rules/checkpoints retained. Native8071/3 GPU;16 regressions pass;approved32 JSON unchanged. Final A Android errors0/warnings0. {label}:{device["frames"]} frames,checked clear15/5 left and retry;zero audited runtime/render/Hud/text faults;packaged legacy resource and installed hash verified. Fresh manual33 ready;main app/profile/catalog untouched. Exact RNG/human balance/main-app integration and Review426 tutorial gaps remain open. Level33 IN_REVIEW;34 not started. See445_LEVEL33_SPIRIT_CONTACTS_AND_PROTECTED_SOIL_REVIEW.md and Verification/Evidence/GoldenHeart/Review445/Comparison.html.'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;t=p.read_text(encoding='utf-8-sig')
 # Replace this review's earlier device handoff if the phone becomes available later.
 t=re.sub(r'\n18 November review445 LEVEL33:.*?\n','\n',t)
 first,rest=t.split('\n',1);p.write_text(first+'\n\n'+update+'\n'+rest,encoding='utf-8')
p=ROOT/'Codex_Handoff/Documentation/444_LEVEL32_COVERED_PILLARS_AND_BARE_SOIL_REVIEW.md';t=p.read_text(encoding='utf-8-sig')
approval='18 November2026 follow-up:owner approved final Level32 Review444 B and authorized Level33. Frozen definition/APK hashes are in Review445/Approved32.json;Level32 JSON remains unchanged.'
if approval not in t:p.write_text(t.rstrip()+'\n\n'+approval+'\n',encoding='utf-8')
print('PASS: Level33 findings,parity,reference proof and current documentation written for '+label+'.')
