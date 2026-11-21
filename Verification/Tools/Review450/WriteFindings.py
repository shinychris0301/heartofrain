from pathlib import Path
import hashlib,html,json,re
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Verification/Evidence/GoldenHeart/Review450';SRC=ROOT/'Unity/Assets/HeartOfTheRain';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(OUT/name).write_text(json.dumps(j,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildA/BuildReceipt.json');folder='Phone' if (OUT/'Phone/InstalledReceipt.json').exists() else 'LDPlayer'
d=read(OUT/folder/'DeviceChecks.json');m=read(OUT/folder/'ManualChecks.json');i=read(OUT/folder/'InstalledReceipt.json');c=read(OUT/folder/'CleanupReceipt.json')
assert n['status']=='PASS_LEVEL38_NATIVE450' and n['engineErrors']==0 and (n['version2FloorEvents'],n['version3FloorEvents'],n['compatibleCheckpoints'])==(96,95,15)
assert b['status']=='PASS_ISOLATED_REVIEW450' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review450/GoldenHeart_GameplayReview450A.apk');assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL38_DEVICE450' and d['finalWon'] and d['retryPassed'] and d['legacyResourcePassed'] and d['crateDebrisFrames']>0
assert (d['crates'],d['crateHits'],d['opened'],d['collected'],d['retired'],d['floorCells'])==(40,52,5,20,5,95)
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert m['status']=='MANUAL_LEVEL38_READY' and m['actions']==0 and (m['moves'],m['cratesRemaining'],m['bulbsRemaining'],m['floorRemaining'])==(27,40,20,95)
assert c['mainPackageUnchanged'] and not c['mainDataTouched']
approved=read(OUT/'Approved37.json');assert sha(SRC/'M47/Data/Levels/C01_L037.json')==approved['levelJSONSHA256']
files=['M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/CoveredFloorPropagation409.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedFloorSurface407.cs','App/Profile/Runtime/VersionedLevel117.cs','M47/Data/Levels/C01_L038.json','Resources/HOTR_LegacyLevels450/C01_L038.json']
files += [p.relative_to(SRC).as_posix() for group in ['Review407','Review431'] for p in (SRC/'Gameplay/Art'/group).rglob('*') if p.is_file() and p.suffix in ['.png','.shader']]
parity=[]
for rel in files:
 assert sha(SRC/rel)==sha(CLONE/rel),rel
 parity.append(dict(path=rel,sha256=sha(SRC/rel)))
qa='Verification/Review450/FourTileDeviceReview450.cs';assert sha(CLONE/qa)==sha(ROOT/'Verification/Tools/Review450/FourTileDeviceReview450.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY450',files=parity,deviceHarnessSHA256=sha(CLONE/qa)))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if 'status' in j and 'checks' in j:
  assert j['status'].startswith('PASS_') and not j.get('error'),str(p)
  reg.append(dict(file=p.relative_to(OUT).as_posix(),status=j['status'],checks=j['checks']))
assert len(reg)==25,len(reg)
prior=read(SRC/'Resources/HOTR_LegacyLevels450/C01_L038.json');new=read(SRC/'M47/Data/Levels/C01_L038.json')
for key in ['activeCells','obstacles','goals','tileSeed','columns','rows','movesProposal','coveredFloorCells']:assert prior[key]==new[key],key
assert new['initialPowerUps']==[] and len(new['initialTiles'])==35 and new['floorTransportVersion']==3 and new['anchoredCrates']
assert [x for x in new['initialTiles'] if x['x']==8]==[x for x in prior['initialTiles'] if x['x']==8]
save('DataDiff.json',dict(status='PASS_NARROW_LEVEL38_DIFF450',preserved=['99-cell nine-column adaptation','all obstacle anchors and HP','27 moves','40 crates / 20 lights / 95 floor','four empty covered seeds','seed35038','eleven extra-lane colors','approved37'],cleanColors=new['initialTiles'],removedAutomaticPowers=prior['initialPowerUps'],cabinetColorVersion=1,anchoredCrates=True,floorTransportVersion=3,refillBelowFixedObstacles=False,exactPredecessorSHA256=sha(SRC/'Resources/HOTR_LegacyLevels450/C01_L038.json')))
limits=['The native8x11 board has88 cells and84 floor targets; the approved9x11 adaptation has99 cells and95 floor targets, including eleven extra-lane tiles. This is an explicit adaptation, not an exact mask match.','Native clear is27 actions /0 left with five automatic Sky Drop bodies. Local clean clear is '+str(n['routeActions'])+' /'+str(n['routeMovesLeft'])+' left; human difficulty and exact outcome parity are unverified.','The first local ordinary swap (5,9)->(5,8) is adapted from clean colors; native first input uses an event power. Exact later native RNG,targeting,contact/refill timing,audio and hidden HP rules remain unverified.','Only the outside-board tap and first ordinary swipe are OS inputs. Remaining actions use normal-speed GameplayScreen handlers, not wholly manual play.','Main-app settlement,celebrations,ads,payments and hosted catalog deployment are outside this isolated preview. Earlier Review426 tutorial gaps remain open.']
f=dict(status='PASS_LEVEL38_REVIEW450A_READY_FOR_OWNER',date='2026-11-18',level=38,ownerApprovedThrough=37,deviceFolder=folder,native=n,device=d,installed=i,build=b,cleanup=c,regressions=reg,mainInstalledAppTouched=False,hostedCatalogDeployed=False,level39Started=False,limitations=limits,apk=str(apk))
save('Findings.json',f)
cards=[('Reference/BeforeBonus22_5.png','Reference clean entry: all24 ordinary colors before event delivery'),('Reference/OpeningWithAids.png','Native8-column opening includes five event bodies; they are not copied'),('Reference/First.png','Reference crates stay above the four bare floor seeds'),(folder+'/ManualOpening.png','Final installed27-move opening:40 crates /20 lights /95 floor'),('NativeCabinetsHP5.png','Actual Unity GPU:28 ordinary and12 reinforced crates,five cabinets,four bare seeds'),('NativeCabinetsHP4.png','Actual Unity GPU:open cabinets and final wooden crate stage'),(folder+'/FallingCrateDebris.png','Live falling straps and wood fragments'),(folder+'/ColoredFlights.png','Live matching light collections'),(folder+'/FloorSpread.png','Live contact-timed purple-floor spread'),(folder+'/Final.png','Checked clear:all objectives complete'),(folder+'/RetryOpening.png','Retry restores the complete clean opening')]
images=''.join('<figure><a href="'+p+'"><img loading="lazy" src="'+p+'"></a><figcaption>'+html.escape(label)+'</figcaption></figure>' for p,label in cards)
body='''<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level38 Review450</title><style>body{font:16px system-ui;margin:24px;background:#eef6fc;color:#122b42}main{max-width:1200px;margin:auto}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:20px}figure{margin:0;background:white;padding:12px;border-radius:10px}img{display:block;max-width:100%;max-height:720px;margin:auto}figcaption{padding:12px 0}video{max-height:780px;max-width:100%}li{margin:8px 0}</style><main>'''
body+='<h1>Level38 · Review450 A</h1><p>Owner approved Level37; the separate Level38 preview is ready for review. Main app and saved profile retained.</p><p>Approved9×11/99-cell adaptation;27 moves,40 fixed crates,five color-selective cabinets/20 lights,four initially empty covered seeds and95 new floor cells. All24 native clean colors mapped;eleven extra-lane colors retained;five unearned powers removed. Approved art reused.</p>'
body+=f"<p>Native:{n['checks']} assertions /three GPU renders,zero engine errors. All25 regressions passed. {folder}:{d['frames']} audited frames,clear{d['actions']}/{n['routeMovesLeft']} left and retry;{d['crateDebrisFrames']} crate-fragment frames. Build errors0/warnings0.</p>"
body+='<p>Floor transport3 fixes duplicate retimed animation events. The same15-move model route/checkpoints/RNG/goals are identical under version2 and3;version2 reports96 events,version3 exactly95. Approved version2 levels retain their rules.</p>'
body+='<p><a href="Findings.json">Full findings</a> · <a href="NativeChecks.json">Native checks</a> · <a href="'+folder+'/DeviceChecks.json">Device checks</a> · <a href="Reference/Observations.json">Reference scope</a> · <a href="DataDiff.json">Data diff</a> · <a href="SourceCloneParity.json">Source/art clone parity</a></p><h2>Limits</h2><ul>'+''.join('<li>'+html.escape(x)+'</li>' for x in limits)+'</ul><h2>Evidence</h2><div class="grid">'+images+'</div>'
video=folder+'/CratesCabinetsFloorGameplay.mp4'
if (OUT/video).exists():body+='<h2>Recorded gameplay</h2><video controls preload="metadata" src="'+video+'"></video>'
(OUT/'Comparison.html').write_text(body+'</main>',encoding='utf-8')
doc='''# Review450 — Level38 fixed crates, colored cabinets and spreading floor

Owner approved Level37 Review449 B. Level38 only is ready for review; Level39 has not started. Main installed game/profile and hosted catalog are untouched.

Reference L038 ledger/opening and encoded22.5s clean entry show8×11/88 cells,27 moves,40 crates,20 lights,84 floor targets and five automatic Sky Drop bodies. All24 clean top-row colors are mapped. The approved nine-column99-cell adaptation remains:eleven extra-lane colors,four empty covered lower-left seeds and95 floor targets. Obstacle anchors/HP,seed35038 and27 moves are unchanged. Removed the five event powers and stale formation metadata. Native first input uses an event body; local first ordinary swap is (5,9)->(5,8).

Opening/first-action reference frames retain reinforced crates above bare floor. New38 therefore anchors all40 crates and uses top-entry-only refill. Twenty-eight crates are one-hit; twelve have the approved reinforced-to-wood-to-cleared stages. Approved falling wood/straps,centered four-color cabinet masks/flights/retirement and deep-purple connected floor are reused. Header order follows crate,light,floor. Known families repeat no forced tutorial.

The initial native test found96 floor events for95 new cells: a later-planned power had retimed a previously recorded cell but left its old event. Model GoalDelta/coverage were already idempotent. New floor transport3 keeps only the earliest visible owner during chain finalization. Version3 is allowed only on new38; versions0–2 retain their original rules. A direct comparison of the same15-move route reproduces96 V2 events versus95 V3 events while exact model checkpoints,goals,inventory and RNG remain identical after every move. Animation/HUD event duplication is fixed without granting another cell.

Exact predecessor JSON is retained under HOTR_LegacyLevels450 with five event powers,falling crates,old cabinet/floor rules and internal refill. Hash resolution and version2 checkpoint restore remain valid. New38 uses checkpoint8; older85-cell HOTR_LegacyLevels117 attempts still recover. Approved Level37 JSON remains hash-identical.

'''
doc+=f"Native Unity2022.3.62f3:{n['checks']} assertions,three actual GPU renders,zero engine errors. All25 targeted regressions pass. Functional no-stock clear:{n['routeActions']} actions/{n['routeMovesLeft']} moves left,40 crates/52 layers,five cabinet openings,20 lights/five retirements,95 new floor cells,{n['createdPowers']} earned powers,{n['topSpawns']} top births. Established qualified Unity6 Android clone:errors0/warnings0;source,data,critical art and harness parity plus restored build settings/production guards verified. {folder}:{d['frames']} audited frames,actual OS outside rejection and first ordinary swipe,checked normal-speed remaining actions,clear and retry;{d['crateDebrisFrames']} crate-fragment frames. Zero audited runtime/exception/HUD/mesh/material/text/bounds faults. Installed APK/predecessor hashes verified;fresh manual38 has27 moves,40/20/95 goals,four empty seeds,zero powers,tools3,no auto input or timeout. Superseded phone QA37 is archived/removed.\n\n"
doc+='Limits: '+' '.join(limits)+'\n\n'
doc+='Changed source:C01_L038.json;BoardModel cabinet/version guards;CoveredFloorPropagation409 earliest-event canonicalization;BoardPresentation header order;VersionedLevel117 and fixture;new LevelThirtyEight450Verification;predecessor JSON/meta. Approved art/GUIDs reused;no image generation. Tools:Verification/Tools/Review450. Evidence:Verification/Evidence/GoldenHeart/Review450/Comparison.html. All source/build/cache/log/APK paths use E:.\n\nAPK:'+str(apk)+'. Package:com.heartoftherain.review450. SHA256:'+b['apkSha256']+'.\n'
name='450_LEVEL38_FIXED_CRATES_CABINETS_AND_FLOOR_REVIEW.md';(ROOT/'Codex_Handoff/Documentation'/name).write_text(doc,encoding='utf-8')
head=f"18 November review450 LEVEL38: Owner approved37 Review449 B. Retained9x11/99 adaptation,27 moves,40 crates/20 lights/95 floor,four empty seeds and seed35038. All24 native clean colors mapped;11 extra-lane colors retained;5 event powers removed. Fixed crates,top-entry refill,colored cabinets,timed purple floor and crate/light/floor header order enabled. V3 fixes duplicate retimed floor events;15 identical model checkpoints prove96 V2 events versus95 V3 without changed model/RNG/goals. Exact prior/older85-cell definitions retained;approved37 unchanged. Native{n['checks']}/3GPU;25 regressions pass. Android errors0/warnings0. {folder}:{d['frames']} frames,checked clear{n['routeActions']}/{n['routeMovesLeft']} left and retry,{d['crateDebrisFrames']} crate-fragment frames;zero audited faults. Installed/resource hashes/fresh manual38 verified;QA37 archived/removed. Main/profile/catalog untouched. Native8-column aided27/0 differs from local9-column clean{n['routeActions']}/{n['routeMovesLeft']};exact RNG/contact/refill/audio/human balance,main-app integration and Review426 tutorial gaps remain open. Level38 IN_REVIEW;39 not started. See {name} and Verification/Evidence/GoldenHeart/Review450/Comparison.html."
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig')
 if not s.splitlines()[2].startswith('18 November review450'):s=s.replace('\n\n','\n\n'+head+'\n\n',1)
 p.write_text(s,encoding='utf-8')
print(f['status'])
