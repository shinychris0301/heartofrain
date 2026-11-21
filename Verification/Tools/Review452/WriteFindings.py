from pathlib import Path
import json,hashlib,html,difflib,re
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review452';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(OUT/name).write_text(json.dumps(j,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildA/BuildReceipt.json');d=read(OUT/'Phone/DeviceChecks.json');m=read(OUT/'Phone/ManualChecks.json');i=read(OUT/'Phone/InstalledReceipt.json');c=read(OUT/'Phone/CleanupReceipt.json')
assert n['status']=='PASS_LEVEL40_NATIVE452' and n['engineErrors']==0 and n['gpuSamples']==3
assert b['status']=='PASS_ISOLATED_REVIEW452' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review452/GoldenHeart_GameplayReview452A.apk');assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL40_DEVICE452' and d['finalWon'] and d['retryPassed'] and d['legacyResourcePassed']
assert (d['crates'],d['crateHits'],d['wards'],d['wardHits'],d['soilCells'])==(28,56,2,6,28)
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert all(d[k]>0 for k in ['reinforcedFrames','plainFrames','crateDebrisFrames','wardFrames','threadFrames','retirementFrames','absorbFrames','pauseFrames','soilFrames','crumbFrames','interceptions'])
assert m['status']=='MANUAL_LEVEL40_READY' and m['actions']==0 and (m['moves'],m['cratesRemaining'],m['wardsRemaining'],m['soilRemaining'])==(18,28,2,28)
assert c['mainPackageUnchanged'] and not c['mainDataTouched'] and c['retainedCurrent']=='com.heartoftherain.review452'
a=read(OUT/'Approved39.json');assert sha(SRC/'M47/Data/Levels/C01_L039.json')==a['levelJSONSHA256']
files=[x['path'] for x in read(OUT/'SourceBaseline/Receipt.json') if not x['path'].startswith('Verification/')]+['Resources/HOTR_LegacyLevels452/C01_L040.json']
parity=[]
for rel in files:
 assert sha(SRC/rel)==sha(CLONE/rel),rel
 parity.append(dict(path=rel,sha256=sha(SRC/rel)))
assert sha(CLONE/'Verification/Review452/FourTileDeviceReview452.cs')==sha(ROOT/'Verification/Tools/Review452/FourTileDeviceReview452.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY452',files=parity))
prior=read(OUT/'SourceBaseline/M47/Data/Levels/C01_L040.json');now=read(SRC/'M47/Data/Levels/C01_L040.json')
assert prior['activeCells']==now['activeCells'] and prior['obstacles']==now['obstacles'] and prior['coveredFloorCells']==now['coveredFloorCells'] and prior['goals']==now['goals'] and prior['tileSeed']==now['tileSeed'] and prior['movesProposal']==now['movesProposal']
save('DefinitionDiff.json',dict(status='PASS_RETAINED_LEVEL40_GEOMETRY452',unchanged=['84-cell mask','9x10 dimensions','18 moves','seed355040','28 reinforced crate anchors/HP','two3-hit seal anchors/HP','28 protected soil footprints','28/2/28 goals'],changed={k:dict(before=prior.get(k),after=now.get(k)) for k in now if prior.get(k)!=now[k]},approved39Unchanged=True))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if 'status' in j and j['status'].startswith('PASS_'):reg.append(dict(report=p.relative_to(OUT).as_posix(),status=j['status'],checks=j.get('checks')))
assert len(reg)==27,len(reg)
save('RegressionSummary.json',dict(status='PASS_27_REGRESSIONS452',reports=reg))
patch=[]
for row in read(OUT/'SourceBaseline/Receipt.json'):
 rel=row['path'];old=(OUT/'SourceBaseline'/rel).read_text(encoding='utf-8-sig');new=(SRC/rel).read_text(encoding='utf-8-sig');patch.extend(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile='before/'+rel,tofile='after/'+rel))
(OUT/'SourceChanges.patch').write_text(''.join(patch),encoding='utf-8')
assert not any(line.startswith('+') and not line.startswith('+++') and line.rstrip('\n').endswith((' ','\t')) for line in patch)
facts=dict(status='PASS_REVIEW452',level=40,approval='Level39 approved by owner;Level40 remains IN_REVIEW',native=n,device=d,apkSHA256=b['apkSha256'],mainApplication='com.heartoftherain.game337/0.9.170 preserved',limitations=['Nine-column84-cell adaptation differs from native8-column74-cell board.','Native timed Bomb Hill orb andtwo owned Hammers are excluded;no win-streak mechanic inferred.','Local checked6-move clear is automated and does not establish human difficulty or exact Match Villains RNG/refill/contact/audio parity.','Only isolated Level40 preview qualified;main app/profile/backend/catalog untouched;earlier Review426 tutorial gaps remain open.','Level41 not started.'])
save('Findings.json',facts)
summary=f'''Level 40 review — rightward Guardian Seals, reinforced crates and soil

Owner approved Level 39. The retained Level 40 has 9 columns × 10 rows / 84 active cells, 18 moves, 28 reinforced crates, two three-hit seals and 28 protected soil cells. Seed, mask, obstacle anchors and goals are unchanged.

Fixed the inactive beam path for left-mounted seals: an opt-in version now sends red threads rightward, consumes falling power-ups at their first crossing without firing them, and uses the approved absorption burst, short hit-pause and falling wood. Levels 30/35 retain their leftward rules. Reused approved two-stage crate art and connected brown soil/crumbs; soil counters wait for the destroyed crate body to retire. Mapped 42 clean native colors, retained ten extra-lane colors and removed the timed event orb. No stock tools or event grant added.

Native Unity2022: {n['checks']} checks, three actual GPU stage samples, zero errors; all 27 targeted regressions pass. Android build: zero errors/warnings. Realme: {d['frames']} audited frames, actual OS outside-mask rejection and first swipe, remaining normal-speed checked handlers, complete clear in {d['actions']} moves / {n['routeMovesLeft']} left and retry. Exactly 56 crate contacts, six seal contacts and 28 soil cells; {d['interceptions']} falling-power absorption(s), {d['absorbFrames']} burst frames and {d['pauseFrames']} hit-pause frames. Zero audited runtime, HUD, terrain, material, bounds or text faults. Installed APK hash, predecessor resource and fresh manual opening verified. Approved QA39 archived/uninstalled after qualification; main app337/0.9.170 and its data preserved.

Limits: native8-column/74-cell board differs from this approved9-column adaptation. Native17-move clear used a timed orb andtwo owned Hammers; local6-move scripted clear is not human balance or exact parity. Later RNG/contact/refill/audio, main-game integration and earlier Review426 tutorial gaps remain open. Level40 IN_REVIEW. Level41 not started.

APK: E:\\HOTR_BuildTemp\\Review452\\GoldenHeart_GameplayReview452A.apk
SHA256: {b['apkSha256']}
'''
(OUT/'TEST_FINDINGS_AND_NEXT_STEPS.txt').write_text(summary,encoding='utf-8')
figures=[('Reference/CleanBeforeOrb.png','Reference: clean entry before timed orb delivery'),('Phone/ManualOpening.png','Realme: untouched manual Level40'),('NativeCrateHP2.png','Native GPU: reinforced stage'),('NativeCrateHP1.png','Native GPU: plain stage'),('NativeCrateHP0.png','Native GPU: cleared soil'),('Phone/AbsorptionPeak.png','Realme: earned power absorbed at red thread'),('Phone/FallingWoodAndStraps.png','Realme: falling wood and reinforcement fragments'),('Phone/SoilCrumbs.png','Realme: exposed soil contact'),('Phone/Final.png','Realme: all goals complete')]
for f,_ in figures:assert (OUT/f).exists(),f
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Level40 / Review452</title><style>body{margin:0;background:#eaf4fd;color:#183049;font:16px/1.6 system-ui}main{max-width:1060px;margin:auto;padding:28px}pre{white-space:pre-wrap;font:inherit}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:20px}figure{margin:0;padding:14px;background:white;border-radius:12px}img{width:100%;height:auto;max-height:800px;object-fit:contain}figcaption{font-weight:600}</style><main><h1>Level40 — Guardian Seals, crates and soil</h1><pre>'''+html.escape(summary)+'</pre><section>'+''.join('<figure><img src="'+html.escape(f)+'"><figcaption>'+html.escape(caption)+'</figcaption></figure>' for f,caption in figures)+'</section><p>Physical-device recording: <a href="Phone/AbsorptionSequence.mp4">power absorption sequence</a>. Extracted from the same passed playthrough; capture overhead affects elapsed timing.</p></main></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=ROOT/'Codex_Handoff/Documentation/452_LEVEL40_RIGHTWARD_SEALS_CRATES_AND_SOIL_REVIEW.md'
doc.write_text('# Level40 — rightward seals, crates and soil\n\n'+summary+'\nChanged runtime/data files: '+', '.join('`'+f+'`' for f in files)+'. New native fixture: `LevelForty452Verification.cs`; reproducible QA tools: `Verification/Tools/Review452`.\n\nEvidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review452/Comparison.html), `NativeChecks.json`, `RegressionSummary.json`, `SourceCloneParity.json`, `DefinitionDiff.json`, phone reports and build receipt.\n',encoding='utf-8')
head=f'18 November review452 LEVEL40: Owner approved39 Review451 A. Retained9x10/84 mask,18 moves,28 reinforced crates,two3-hit left seals,28 protected soil and seed355040. All42 clean native colors mapped;ten extra-lane colors retained;timed orb removed. Scoped rightward interception/red threads,approved absorption/hit-pause/wood,anchored crate stages and timed protected brown soil enabled;30/35 leftward rules unchanged. Exact predecessor/older89-cell recovery retained;approved39 unchanged. Native{n["checks"]}/3GPU;27 regressions pass. Android errors0/warnings0. Realme:{d["frames"]} frames,checked clear{d["actions"]}/{n["routeMovesLeft"]} left and retry;zero audited faults;absorption/pause/debris/soil visible. Installed/resource hashes/fresh manual40 verified;QA39 archived/removed. Main/profile/catalog untouched. Native aided17/1 versus local6/12 is not difficulty parity. Exact RNG/contact/refill/audio,human balance,main-app integration and Review426 tutorial gaps remain open. Level40 IN_REVIEW;41 not started. See452_LEVEL40_RIGHTWARD_SEALS_CRATES_AND_SOIL_REVIEW.md and Verification/Evidence/GoldenHeart/Review452/Comparison.html.\n\n'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig');assert 'review452 LEVEL40' not in s;s=s[:s.index('\n')+1]+'\n'+head+s[s.index('\n')+1:].lstrip('\n');p.write_text(s,encoding='utf-8')
print('PASS_REVIEW452: final artifacts,27 regressions,source/clone parity,manual installation and documentation verified.')
