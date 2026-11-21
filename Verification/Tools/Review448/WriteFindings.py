from pathlib import Path
import hashlib, html, json, re
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Verification/Evidence/GoldenHeart/Review448'
SRC=ROOT/'Unity/Assets/HeartOfTheRain'
CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,value):(OUT/name).write_text(json.dumps(value,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
native=read(OUT/'NativeChecks.json');build=read(OUT/'BuildA/BuildReceipt.json')
folder='Phone' if (OUT/'Phone/InstalledReceipt.json').exists() and read(OUT/'Phone/InstalledReceipt.json')['apkSHA256']==build['apkSha256'] else 'LDPlayer'
label='physical realme' if folder=='Phone' else 'dedicated LDPlayer'
device=read(OUT/folder/'DeviceChecks.json');manual=read(OUT/folder/'ManualChecks.json')
installed=read(OUT/folder/'InstalledReceipt.json');cleanup=read(OUT/folder/'CleanupReceipt.json')
assert native['status']=='PASS_LEVEL36_NATIVE448' and native['engineErrors']==0
assert build['status']=='PASS_ISOLATED_REVIEW448' and build['errors']==build['warnings']==0
assert device['status']=='PASS_LEVEL36_DEVICE448' and device['finalWon'] and device['retryPassed'] and device['legacyResourcePassed']
assert device['actions']==native['routeActions']==14
assert (device['released'],device['boxesRemoved'],device['opened'],device['collected'],device['retired'],device['floorCells'])==(24,19,10,40,10,79)
assert all(device[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert installed['status']=='PASS_MANUAL_INSTALL448' and installed['apkSHA256']==build['apkSha256']
assert manual['status']=='MANUAL_LEVEL36_READY' and manual['actions']==manual['createdPowers']==0
assert (manual['moves'],manual['ghostsRemaining'],manual['bulbsRemaining'],manual['floorRemaining'])==(30,24,40,79)
assert cleanup['status']=='PASS_QA_CLEANUP448' and not cleanup['mainDataTouched'] and cleanup['mainPackageUnchanged']
assert sha(SRC/'M47/Data/Levels/C01_L035.json')==read(OUT/'Approved35.json')['levelJSONSHA256']
apk=Path('E:/HOTR_BuildTemp/Review448/GoldenHeart_GameplayReview448A.apk');assert sha(apk)==build['apkSha256']
files=['M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/CoveredFloorPropagation409.cs','M46/Runtime/ColoredCabinet431.cs','M48/Runtime/AdvancedObstacleRulesPure.cs','M48/Runtime/AdvancedObstaclePresentationPure.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedFloorSurface407.cs','M47/Runtime/CoveredFloorVisual255.cs','App/Profile/Runtime/VersionedLevel117.cs','M47/Data/Levels/C01_L036.json','Resources/HOTR_LegacyLevels448/C01_L036.json']
files += [p.relative_to(SRC).as_posix() for group in ['Review407','Review431'] for p in (SRC/'Gameplay/Art'/group).rglob('*') if p.is_file()]
parity=[]
for rel in files:
 a,b=SRC/rel,CLONE/rel;assert b.exists(),rel
 if sha(a)==sha(b):parity.append(dict(path=rel,sha256=sha(a),parity='exact bytes'));continue
 assert rel.endswith('.meta'),rel
 matched={}
 for key in ['guid','enableMipMap','sRGBTexture','isReadable','filterMode','maxTextureSize','textureType','spriteMode','spritePixelsToUnits','alphaIsTransparency']:
  pat=r'^\s*'+key+r': (.*)$';left,right=re.findall(pat,a.read_text(),re.M),re.findall(pat,b.read_text(),re.M);assert left==right,(rel,key)
  if left:matched[key]=left
 assert 'guid' in matched
 parity.append(dict(path=rel,sourceSHA256=sha(a),cloneSHA256=sha(b),matched=matched,parity='same GUID and critical imports;Unity-generated metadata differs'))
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY448',files=parity))
level=read(SRC/'M47/Data/Levels/C01_L036.json');prior=read(SRC/'Resources/HOTR_LegacyLevels448/C01_L036.json')
fields=sorted(k for k in level.keys()|prior.keys() if level.get(k)!=prior.get(k))
assert all(level[k]==prior[k] for k in ['columns','rows','activeCells','obstacles','goals','coveredFloorCells','tileSeed','movesProposal'])
colors={(t['x'],t['y']):t['color'] for t in level['initialTiles']}
for y,row in zip(range(10,5,-1),read(OUT/'Reference/Colors.json')['rowsTopToBottom']):
 for x,color in enumerate(row):assert colors[x,y]==color
assert len(colors)==20 and not level['initialPowerUps']
save('DataDiff.json',dict(status='PASS_LEVEL36_DATA_DIFF448',changedFields=fields,oldSHA256=sha(SRC/'Resources/HOTR_LegacyLevels448/C01_L036.json'),currentSHA256=sha(SRC/'M47/Data/Levels/C01_L036.json'),mappedColors=20,removedEventPowers=5,unchanged=dict(columns=9,rows=11,active=83,moves=30,ghosts=24,boxes=19,cabinets=10,lights=40,floor=79,seeds=4,seed=35036)))
regressions=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 d=read(p)
 if not isinstance(d,dict) or 'status' not in d:continue
 assert d['status'].startswith('PASS_') and not d.get('error'),p
 c=d.get('checks');regressions.append(dict(file=p.relative_to(OUT).as_posix(),status=d['status'],checks=len(c) if isinstance(c,list) else c))
assert len(regressions)==23,len(regressions)
limits=['The native clear took 24 actions / 6 left with five automatic event bodies and one unattributed Rocket. Local clean clear is 14 / 16 left. This is not matched difficulty or exact outcome parity.',
 'The native first action swaps granted powers. The local first ordinary swipe is adapted to the clean checkerboard; its 20 spirits / 39 lights / 79 floor differs from the aided 22 / 37 / 79 checkpoint.',
 'Exact later native RNG, targeting, transport paths and human difficulty remain unverified. Top-entry-only local refill preserves the four initial empty floor cells.',
 'Only the outside-mask tap and first ordinary swipe are OS inputs; the remaining 13 actions use normal-speed checked GameplayScreen handlers. This is not wholly manual play.',
 'Main-app settlement, celebrations, ads, payments and hosted catalog deployment are outside this isolated preview. Earlier Review426 tutorial gaps remain open.']
if folder!='Phone':limits.insert(0,'Physical Level36 testing is pending;the current final preview is certified on LDPlayer only.')
summary=dict(status='PASS_LEVEL36_REVIEW448A_READY_FOR_OWNER',date='2026-11-18',level=36,ownerApprovedThrough=35,deviceFolder=folder,native=native,device=device,installed=installed,build=build,cleanup=cleanup,regressions=regressions,mainInstalledAppTouched=False,hostedCatalogDeployed=False,level37Started=False,apk=apk.as_posix(),limitations=limits)
save('Findings.json',summary)
figures=[('Clean reference colors before bonus','Reference/BeforeBonus.png'),('Reference cabinet and spirit layout','Reference/OpeningWithAids.png'),('Eight spirits in one native action','Reference/EightSpirits.png'),('Installed clean opening',folder+'/Opening.png'),('Open colored-light cabinets',folder+'/OpenCabinets.png'),('Colored flights to the goal',folder+'/ColoredFlights.png'),('Large rising spirits',folder+'/RisingSpirits.png'),('Spirit bank retirement',folder+'/SpiritRetirement.png'),('Connected purple floor spread',folder+'/FloorSpread.png'),('Full clear',folder+'/Final.png'),('Fresh manual preview',folder+'/ManualOpening.png')]
cards=''.join('<figure><figcaption>'+html.escape(title)+'</figcaption><a href="'+path+'"><img loading="lazy" src="'+path+'"></a></figure>' for title,path in figures)
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level 36 — Review448 A</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page+='<h1>Level 36: spirits, cabinets and spreading floor</h1><p class="note">Level 35 is approved. Level 36 preserves the exact 9 × 11 / 83-cell layout and 30 moves. Twenty clean Leaf/Sun checkerboard colors replace the draft opening; five copied event powers are removed.</p>'
page+='<p>Goals: 24 spirits from 19 persistent boxes, 40 colored lights from ten 2 × 2 cabinets, and 79 new floor cells from four precovered seeds. Opening a cabinet reveals its four lights; matching colors collect them independently. Spirit contacts are deduplicated without the disproved six-spirit ceiling. The last spirit retires all boxes. Purple floor uses timed directional transport. The four purple cells below the right bank begin empty.</p>'
page+=f'<p>Native Unity 2022: {native["checks"]} assertions / {native["gpuSamples"]} GPU renders. 23 regressions pass. {label}: {device["frames"]} audited frames, 14-action clear / 16 moves left and retry. All 24 spirits, 19 boxes, 40 lights, ten cabinet openings/retirements and 79 floor cells settle once. Zero audited runtime, HUD, mesh, material, text or bounds faults. Android build: zero errors/warnings. Installed APK and predecessor-resource hashes verified.</p>'
page+='<p><a href="Findings.json">Findings</a> · <a href="NativeChecks.json">Native checks</a> · <a href="'+folder+'/DeviceChecks.json">Android audit</a> · <a href="SourceCloneParity.json">Source parity</a> · <a href="DataDiff.json">Data diff</a> · <a href="Reference/Observations.json">Reference comparison</a></p><section>'+cards+'</section><h2>'+label+' gameplay recording</h2><video controls preload="metadata" src="'+folder+'/SpiritCabinetFloorGameplay.mp4" poster="'+folder+'/Opening.png"></video><h2>Scope and limits</h2><ul>'+''.join('<li>'+html.escape(s)+'</li>' for s in limits)+'</ul><p>Separate package com.heartoftherain.review448. Fresh manual opening: 30 moves, all goals, no powers, tool stock 3, no automatic play or timeout. Superseded QA34/35 removed where installed after report archival. Main app/profile/catalog untouched. Level 37 has not started.</p></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=f'''# Level 36: persistent spirits, colored cabinets and spreading floor

18 November 2026. Owner approved Level 35 Review447 C and authorized Level 36. Review448 A is **IN_REVIEW on {label}**. Main app/profile, release and hosted catalog remain unchanged. Level 37 has not started.

Preserved exact native 9-column / 11-row / 83-cell mask, 30 moves, 19 Spirit Boxes / 24 spirits, ten four-cell cabinets / 40 lights, four precovered purple cells and 79 new floor targets. Entry segment 2 at encoded 40.0 seconds shows all 20 ordinary tiles in a Leaf/Sun checkerboard. The draft's four-color opening was incorrect. Removed five copied SkyDrop powers; a separate later native Rocket is not copied because the clean frame shows an ordinary Sun in that slot. All geometry, obstacle anchors, objectives and seed 35036 remain unchanged. Four purple cells at x5–8,y2 start empty, using top-entry-only refill.

Enabled approved centered color-selective cabinets, independent four-color masks, colored flights and complete retirement. Native action 3 reduces spirits from 22 to 14, disproving the old six-release ceiling. New36 deduplicates each emitter per activation and retains all nineteen boxes until the shared quota reaches zero. Approved open-box and large rising-spirit visuals are reused. Spreading floor remains deep purple with contact-timed directional transport version 2; it is not clearing soil. Header goal order is spirits, lights, floor. Already-known families do not repeat a forced tutorial; removed the draft's stale cabinet introduction.

Exact predecessor JSON is retained under HOTR_LegacyLevels448 with five powers, fixed-order/two-hit-limit cabinets, six-spirit ceiling, old floor and internal refill. Current checkpoint version 8 and predecessor state restore by source hash. Older 93-cell HOTR_LegacyLevels117 recovery remains. Approved Level35 JSON is hash-identical.

Native Unity 2022.3.62f3: {native['checks']} assertions, three GPU renders, zero engine errors. Checks cover all opening colors, four bare seed cells, independent cabinet contacts, absent-color rejection, eight same-action spirit contacts, duplicate contact rejection, all-bank retirement, saved/RNG recovery, both playback compilers, goal ordering, monotonic floor timing, top-entry births and a complete no-stock route. Result: 14 actions / 16 left, 24 spirits / 19 retired boxes, ten openings / 40 lights / ten cabinet retirements, 79 new floor cells, 31 earned powers and 582 top births. All 23 targeted regressions pass, including approved Level35, earlier cabinets/floor/spirits/tutorials and legacy36.

Established qualified Unity 6 Android clone: zero build errors/warnings; final source/data/art parity and restored settings/production guards verified. {label}: {device['frames']} audited frames; actual OS outside-mask rejection and first ordinary swap, then 13 normal-speed checked handlers. Full clear, all required effect phases and retry pass. Zero audited runtime, exception, HUD, mesh, material, text or bounds faults. Exact predecessor resource and installed APK hashes verified. Fresh manual36: 30 moves, 24/40/79 objectives, four empty purple seed cells, zero powers/accepted actions, tools 3, no automatic play or timeout. Previous isolated QA reports archived before removal. Main phone app remains version 0.9.170 / code337 when tested.

Limits: {' '.join(limits)}

Changed source: Level36 JSON and corrected metadata; narrowly scoped cabinet/spirit guards; three-goal header ordering; VersionedLevel117 and fixture; new LevelThirtySix448Verification, refreshed legacy connected-icon assertion and predecessor JSON/meta. Approved artwork and GUIDs reused. No new image generation or design changes. Tools: Verification/Tools/Review448. All project/build/cache/log/APK paths are on E:.

APK: {apk.as_posix()}. Package: com.heartoftherain.review448. SHA-256: {build['apkSha256']}. Evidence: Verification/Evidence/GoldenHeart/Review448/Comparison.html, Findings.json, NativeChecks.json, {folder}/DeviceChecks.json, {folder}/InstalledReceipt.json, SourceCloneParity.json, DataDiff.json and Reference/Observations.json.
'''
name='448_LEVEL36_SPIRITS_COLORED_CABINETS_AND_FLOOR_REVIEW.md'
(ROOT/'Codex_Handoff/Documentation'/name).write_text(doc,encoding='utf-8')
update=f'18 November review448 LEVEL36: Owner approved Level35 Review447 C. Exact9x11/83 cells,30 moves,19 boxes/24 spirits,ten2x2 cabinets/40 lights,four floor seeds/79 targets and seed35036 retained. All20 clean checkerboard colors mapped;five streak powers removed. Colored cabinet masks,uncapped distinct spirit contacts,timed spreading floor2,empty initial seed cells and ghost/light/floor header order enabled. Exact prior rules/checkpoints retained;approved35 unchanged. Native {native["checks"]}/3 GPU;23 regressions pass. Android errors0/warnings0. {label}: {device["frames"]} frames,checked clear14/16 left and retry,zero audited runtime/HUD/mesh/material/text/bounds faults. Installed/resource hashes and fresh manual36 verified;old QA34/35 archived/removed where present. Main app/profile/catalog untouched. Native aided24/6 versus local clean14/16 is not difficulty parity;exact later RNG/transport,human balance,main-app integration and Review426 tutorial gaps remain open. Level36 IN_REVIEW;37 not started. See {name} and Verification/Evidence/GoldenHeart/Review448/Comparison.html.'
for filename in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/filename;t=re.sub(r'\n18 November review448 LEVEL36:.*?\n','\n',p.read_text(encoding='utf-8-sig'));first,rest=t.split('\n',1);p.write_text(first+'\n\n'+update+'\n'+rest,encoding='utf-8')
print('PASS: Level36 findings, source parity, reference mapping and current documentation written for '+label+'.')
