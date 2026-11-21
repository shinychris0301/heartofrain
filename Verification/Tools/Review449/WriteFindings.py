from pathlib import Path
import hashlib,html,json,re
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Verification/Evidence/GoldenHeart/Review449';SRC=ROOT/'Unity/Assets/HeartOfTheRain';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,value):(OUT/name).write_text(json.dumps(value,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildB/BuildReceipt.json');folder='Phone' if (OUT/'Phone/InstalledReceipt.json').exists() else 'LDPlayer'
d=read(OUT/folder/'DeviceChecks.json');m=read(OUT/folder/'ManualChecks.json');i=read(OUT/folder/'InstalledReceipt.json');c=read(OUT/folder/'CleanupReceipt.json')
assert n['status']=='PASS_LEVEL37_NATIVE449' and n['engineErrors']==0
assert b['status']=='PASS_ISOLATED_REVIEW449' and b['errors']==b['warnings']==0
assert sha(Path('E:/HOTR_BuildTemp/Review449/GoldenHeart_GameplayReview449B.apk'))==b['apkSha256']==i['apkSHA256']
assert d['crateDebrisFrames']>0
assert d['status']=='PASS_LEVEL37_DEVICE449' and d['finalWon'] and d['retryPassed'] and d['legacyResourcePassed']
assert (d['beds'],d['bedHits'],d['crates'],d['crateHits'],d['sectionLosses'],d['pillarsCleared'])==(48,48,15,30,25,5)
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert m['status']=='MANUAL_LEVEL37_READY' and m['actions']==0 and (m['moves'],m['bedsRemaining'],m['cratesRemaining'],m['pillarsRemaining'])==(17,48,15,5)
assert c['mainPackageUnchanged'] and not c['mainDataTouched']
approved=read(OUT/'Approved36.json');assert sha(SRC/'M47/Data/Levels/C01_L036.json')==approved['levelJSONSHA256']
files=['M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/EmeraldColumns417.cs','M47/Runtime/ConnectedGrassBed413.cs','M47/Runtime/EmeraldColumnVisual417.cs','M47/Runtime/GameplayScreen.cs','App/Profile/Runtime/VersionedLevel117.cs','M47/Data/Levels/C01_L037.json','Resources/HOTR_LegacyLevels449/C01_L037.json']
parity=[]
for rel in files:
 assert sha(SRC/rel)==sha(CLONE/rel),rel
 parity.append(dict(path=rel,sha256=sha(SRC/rel)))
qa='Verification/Review449/FourTileDeviceReview449.cs';assert sha(CLONE/qa)==sha(ROOT/'Verification/Tools/Review449/FourTileDeviceReview449.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY449',files=parity,deviceHarnessSHA256=sha(CLONE/qa)))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if 'status' in j and 'checks' in j:
  assert j['status'].startswith('PASS_') and not j.get('error'),str(p)
  reg.append(dict(file=p.relative_to(OUT).as_posix(),status=j['status'],checks=j['checks']))
assert len(reg)==24,len(reg)
prior=read(SRC/'Resources/HOTR_LegacyLevels449/C01_L037.json');new=read(SRC/'M47/Data/Levels/C01_L037.json')
for key in ['activeCells','obstacles','goals','tileSeed','columns','rows','movesProposal']:assert prior[key]==new[key],key
assert new['initialPowerUps']==[] and len(new['initialTiles'])==11
save('DataDiff.json',dict(status='PASS_NARROW_LEVEL37_DIFF449',preserved=['99-cell mask','all obstacle anchors and HP','17 moves','15 crates / 5 pillars / 48 beds','seed35037','approved36'],cleanColors=new['initialTiles'],removedAutomaticPowers=prior['initialPowerUps'],version=new['emeraldVisualVersion449'],refillBelowFixedObstacles=False,exactPredecessorSHA256=sha(SRC/'Resources/HOTR_LegacyLevels449/C01_L037.json')))
limits=['Native clear is 11 actions / 6 left with five automatic Sky Drop powers; local clean clear is '+str(n['routeActions'])+' / '+str(n['routeMovesLeft'])+' left. This is not matched difficulty or exact outcome parity.','Native first input uses an event power. Local ordinary (0,8)->(0,7) is adapted; the matching first 42-bed count does not establish later RNG parity.','Approved green grass and Murom-style rods/crates intentionally replace native purple bushes and industrial grinders. Exact native contact/refill timing, sound and human difficulty remain unverified.','Only the outside-board tap and first ordinary swipe are OS inputs. Remaining actions use normal-speed GameplayScreen handlers; this is not wholly manual play.','Main-app settlement, celebrations, ads, payments and hosted catalog deployment are outside this isolated preview. Earlier Review426 tutorial gaps remain open.']
findings=dict(status='PASS_LEVEL37_REVIEW449B_READY_FOR_OWNER',date='2026-11-18',level=37,ownerApprovedThrough=36,deviceFolder=folder,native=n,device=d,installed=i,build=b,cleanup=c,regressions=reg,mainInstalledAppTouched=False,hostedCatalogDeployed=False,level38Started=False,limitations=limits,apk='E:/HOTR_BuildTemp/Review449/GoldenHeart_GameplayReview449B.apk')
save('Findings.json',findings)
cards=[('Reference/BeforeBonus.png','Reference clean entry: eleven ordinary colors before streak delivery'),('Reference/OpeningWithAids.png','Reference: five automatic event bodies; not copied into the test'),(folder+'/ManualOpening.png','Final installed manual Level37: 17 moves, 15 crates / 5 pillars / 48 beds'),('NativeStage0.png','Actual Unity GPU: joined beds, five independent constant-density rods and two-hit crates'),('NativeStage1.png','Actual Unity GPU: shortened rods and final crate layer'),(folder+'/FallingLeaves.png','Physical timing: falling leaf debris'),(folder+'/FallingEmeraldChips.png','Physical timing: shortening pillar and falling crystal chips'),(folder+'/CrateDamage.png','Physical timing: crate damage'),(folder+'/FallingCrateDebris.png','Physical timing: falling metal straps and wood fragments'),(folder+'/AfterAction12.png','Late route: exposed wooden crate stage'),(folder+'/Final.png','Checked clear: every objective complete'),(folder+'/RetryOpening.png','Retry restores the clean opening')]
images=''.join('<figure><a href="'+p+'"><img loading="lazy" src="'+p+'"></a><figcaption>'+html.escape(label)+'</figcaption></figure>' for p,label in cards)
video=folder+'/BedsPillarsCratesGameplay.mp4'
body='''<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level37 Review449</title><style>body{font:16px system-ui;margin:24px;background:#eef6fc;color:#122b42}main{max-width:1200px;margin:auto}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:20px}figure{margin:0;background:white;padding:12px;border-radius:10px}img{display:block;max-width:100%;max-height:720px;margin:auto}figcaption{padding:12px 0}video{max-height:780px;max-width:100%}li{margin:8px 0}</style><main>'''
body+='<h1>Level37 · Review449 B</h1><p>Owner approved Level36; this separate Level37 preview is ready for review. Main app and saved profile retained.</p>'
body+='<p>Exact 9×11 / 99-cell opening; 17 moves; 15 two-hit crates, five five-section pillars and 48 one-hit beds. All eleven clean colors mapped; five unearned streak powers removed. Approved joined green grass, continuous rods, fixed grinders, falling leaves/crystal and staged wooden crates are reused.</p>'
body+='<p>Native: '+str(n['checks'])+' assertions / three GPU renders, zero engine errors. '+str(len(reg))+' regressions passed. '+folder+': '+str(d['frames'])+' audited frames, clear in '+str(d['actions'])+' actions / '+str(n['routeMovesLeft'])+' moves left; retry and installed/resource hashes verified. Build: zero errors/warnings.</p>'
body+='<p><a href="Findings.json">Full findings</a> · <a href="NativeChecks.json">Native checks</a> · <a href="'+folder+'/DeviceChecks.json">Device checks</a> · <a href="Reference/Observations.json">Reference scope</a> · <a href="DataDiff.json">Data diff</a> · <a href="SourceCloneParity.json">Clone parity</a></p>'
body+='<h2>Limits</h2><ul>'+''.join('<li>'+html.escape(x)+'</li>' for x in limits)+'</ul><h2>Evidence</h2><div class="grid">'+images+'</div>'
if (OUT/video).exists():body+='<h2>Recorded phone gameplay</h2><video controls preload="metadata" src="'+video+'"></video>'
body+='</main>';(OUT/'Comparison.html').write_text(body,encoding='utf-8')
doc='''# Review449 — Level37 beds, emerald pillars and reinforced crates

Owner approved Level36 Review448 A. Level37 only is now ready for review; Level38 has not started. Main installed game/profile and hosted catalog are untouched.

The source ledger and clean encoded31.25s entry show exact9×11/99 cells,17 moves,15 reinforced crates,five five-section pillars,48 violet beds and eleven ordinary Leaf/Heart cells in the left column. The clean colors are fully mapped; five automatic Sky Drop powers are removed. Geometry, obstacle positions/HP, objectives and seed35037 remain unchanged. Removed stale unused formation metadata. Native first input uses an event body, so local first ordinary swap is (0,8)->(0,7).

Scoped emeraldVisualVersion449=1 reuses approved constant-density crystal rod crops, fixed grinder bases, moving chips and connected green grass/leaf debris. Prior definitions retain old sprites and internal refill. All15 crates retain two distinct HP stages and their existing falling behavior; one-hit beds clear rather than spread. New refill enters only above authored top entries. Exact previous JSON is packaged under HOTR_LegacyLevels449 and resolves by source hash; older85-cell HOTR_LegacyLevels117 attempts also remain recoverable. Checkpoint version1 and RNG restore exactly. Approved Level36 JSON is hash-identical.

'''
doc+=f"Native Unity2022.3.62f3: {n['checks']} assertions / three GPU renders, zero engine errors. All24 targeted regressions pass. Functional no-stock clear: {n['routeActions']} actions / {n['routeMovesLeft']} moves left,48 bed contacts,30 crate contacts,25 pillar sections/five pillar retirements,{n['createdPowers']} earned powers,{n['topSpawns']} top births. Android build uses the established qualified Unity6 clone; errors0/warnings0; final source/data/harness parity and restored build settings/production guards verified. {folder}: {d['frames']} audited frames, actual OS outside rejection and first ordinary swipe, normal-speed checked remaining actions, complete clear and retry,including {d['crateDebrisFrames']} sampled crate-debris frames. Zero audited runtime/exception/HUD/mesh/material/text/bounds faults. Final installed APK hash and predecessor resource verified; fresh manual37 has17 moves,15/5/48 goals,eleven ordinary tiles,zero powers,tools3,no automatic input or timeout. Old phone QA36 archived/removed after qualification.\n\n"
doc+='Limits: '+' '.join(limits)+'\n\n'
doc+='Changed source: C01_L037.json; narrow version guard in BoardModel; reviewed-level conditions in EmeraldColumnVisual417/ConnectedGrassBed413; VersionedLevel117 and fixture; new LevelThirtySeven449Verification; exact predecessor JSON/meta. Approved art/GUIDs reused; no image generation. Tools: Verification/Tools/Review449. Evidence: Verification/Evidence/GoldenHeart/Review449/Comparison.html. All source/build/cache/log/APK paths use E:.\n\nAPK: '+findings['apk']+'. Package: com.heartoftherain.review449. SHA256: '+b['apkSha256']+'.\n'
name='449_LEVEL37_BEDS_EMERALD_PILLARS_AND_CRATES_REVIEW.md';(ROOT/'Codex_Handoff/Documentation'/name).write_text(doc,encoding='utf-8')
head=f"18 November review449 LEVEL37: Owner approved36 Review448 A. Exact9x11/99 cells,17 moves,15 two-hit crates,five five-section rods,48 one-hit beds and seed35037 retained. All11 clean left-column colors mapped;five streak powers removed. Approved continuous rods/fixed grinders/chips and connected green grass/leaves enabled only for new37;top-entry refill. Exact prior JSON/checkpoints and older85-cell archive retained;approved36 unchanged. Native{n['checks']}/3GPU;24 regressions pass. Android errors0/warnings0. {folder}: {d['frames']} audited frames,checked clear{n['routeActions']}/{n['routeMovesLeft']} left and retry;zero audited runtime/HUD/mesh/material/text/bounds faults. Installed/resource hashes and fresh manual37 verified;old QA36 archived/removed. Main app/profile/catalog untouched. Native aided11/6 versus local clean{n['routeActions']}/{n['routeMovesLeft']} is not difficulty parity;exact RNG/contact/refill/human balance,main-app integration and Review426 tutorial gaps remain open. Level37 IN_REVIEW;38 not started. See {name} and Verification/Evidence/GoldenHeart/Review449/Comparison.html."
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig')
 if not s.splitlines()[2].startswith('18 November review449'):s=s.replace('\n\n','\n\n'+head+'\n\n',1)
 p.write_text(s,encoding='utf-8')
print(findings['status'])
