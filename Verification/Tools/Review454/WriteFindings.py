from pathlib import Path
import json,hashlib,html,difflib,yaml
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Unity/Assets/HeartOfTheRain'
OUT=ROOT/'Verification/Evidence/GoldenHeart/Review454'
CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(OUT/name).write_text(json.dumps(j,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')

n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildA/BuildReceipt.json')
d=read(OUT/'Phone/DeviceChecks.json');m=read(OUT/'Phone/ManualChecks.json')
i=read(OUT/'Phone/InstalledReceipt.json');c=read(OUT/'Phone/CleanupReceipt.json')
assert n['status']=='PASS_LEVEL42_NATIVE454' and n['engineErrors']==0 and n['gpuSamples']==4
assert n['shellDrop']>2 and n['woodDrop']>1 and n['maxSealedVacancies']>=1
assert (n['firstWaveEggHits'],n['firstWaveCrateHits'])==(6,6)
assert b['status']=='PASS_ISOLATED_REVIEW454' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review454/GoldenHeart_GameplayReview454A.apk')
assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL42_DEVICE454' and all(d[k] for k in ['finalWon','retryPassed','legacyResourcePassed','outsideBlockedPassed'])
assert (d['eggs'],d['eggHits'],d['crates'],d['crateHits'])==(40,40,40,40)
assert (d['firstEggs'],d['firstCrates'])==(n['firstEggs'],n['firstCrates'])
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','materialFaultFrames','textFaultFrames','introFrames'])
assert all(d[k]>0 for k in ['eggMotions','crateFrames','woodFrames','intactFrames','crackedFrames','shellFrames','lateShellFrames','fallingEggFrames'])
assert m['status']=='MANUAL_LEVEL42_READY' and m['actions']==0 and (m['moves'],m['eggsRemaining'],m['cratesRemaining'])==(16,40,40)
assert c['mainPackageUnchanged'] and not c['mainDataTouched'] and c['retainedCurrent']=='com.heartoftherain.review454'
a=read(OUT/'Approved41.json');assert sha(SRC/'M47/Data/Levels/C01_L041.json')==a['levelJSONSHA256']

files=[x['path'] for x in read(OUT/'SourceBaseline/Receipt.json') if not x['path'].startswith('Verification/')]
files+=['Resources/HOTR_LegacyLevels454/C01_L042.json','M46/Runtime/BoardModel.cs','M46/Runtime/M46AtlasBank.cs','M47/Runtime/GameplayHUD.cs','M47/Runtime/PlaybackPreparationJob79.cs','M48/Runtime/AdvancedObstacleRulesPure.cs','M48/M48Chapter01Boards.asset','M48/M48GameplayUIAssets.asset']
for group in ['Review356','Review401']:
 files += [p.relative_to(SRC).as_posix() for p in (SRC/'Gameplay/Art'/group).rglob('*') if p.is_file() and ('Egg' in p.name or 'egg' in p.name)]
files=list(dict.fromkeys(files))

def equivalent_single_sprite_metadata(source,clone):
 a=yaml.safe_load(source.read_text(encoding='utf-8-sig'));z=yaml.safe_load(clone.read_text(encoding='utf-8-sig'))
 assert a['guid']==z['guid'] and a['TextureImporter']['spriteMode']==z['TextureImporter']['spriteMode']==1
 for doc in [a,z]:
  ti=doc['TextureImporter'];table=ti.pop('internalIDToNameTable')
  assert table==[] or len(table)==1 and table[0]['second']==source.name.removesuffix('.png.meta')+'_0'
  for settings in ti['platformSettings']:assert settings.pop('serializedVersion') in [3,4]
  sheet=ti['spriteSheet'];sprites=sheet['sprites']
  if sprites:
   assert len(sprites)==1
   width,height=Image.open(source.with_suffix('')).size
   assert sprites[0]['rect']==dict(serializedVersion=2,x=0,y=0,width=width,height=height)
  sheet['sprites']=[]
  assert sheet.pop('customData','') in [None,'']
  assert sheet.pop('spriteCustomMetadata',dict(entries=[]))==dict(entries=[])
 assert a==z,'Unexpected importer difference: '+str(source)
 return dict(path=source.relative_to(SRC).as_posix(),sourceSHA256=sha(source),cloneSHA256=sha(clone),guid=a['guid'],status='PASS_IDENTICAL_TEXTURE_SETTINGS_AND_GUID',qualification='Qualified Unity6 clone adds full-texture single-sprite subasset records and platform serialization4; source Unity2022 retains serialization3. All other import settings are identical. Runtime atlas reads the identical PNG texture.')

parity=[];metadata=[]
for rel in files:
 if sha(SRC/rel)!=sha(CLONE/rel):
  assert rel.endswith('.png.meta'),rel
  metadata.append(equivalent_single_sprite_metadata(SRC/rel,CLONE/rel))
 else:parity.append(dict(path=rel,sha256=sha(SRC/rel)))
assert sha(CLONE/'Verification/Review454/FourTileDeviceReview454.cs')==sha(ROOT/'Verification/Tools/Review454/FourTileDeviceReview454.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY454',files=parity,engineGeneratedMetadata=metadata))

prior=read(OUT/'SourceBaseline/M47/Data/Levels/C01_L042.json');now=read(SRC/'M47/Data/Levels/C01_L042.json')
assert all(prior[k]==now[k] for k in ['activeCells','goals','tileSeed','movesProposal'])
assert [{k:v for k,v in o.items() if k!='hp'} for o in prior['obstacles']]==[{k:v for k,v in o.items() if k!='hp'} for o in now['obstacles']]
assert len(now['initialTiles'])==10 and len(now['initialPowerUps'])==0
save('DefinitionDiff.json',dict(status='PASS_RETAINED_LEVEL42_GEOMETRY454',unchanged=['full90-cell 9-column/10-row mask','16 moves','seed358042','40 egg and40 crate anchors','40/40 goals','approved egg/plain wood art and GUIDs'],changed={k:dict(before=prior.get(k),after=now.get(k)) for k in now if prior.get(k)!=now[k]},approved41Unchanged=True))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if j.get('status','').startswith('PASS_'):reg.append(dict(report=p.relative_to(OUT).as_posix(),status=j['status'],checks=j.get('checks')))
assert len(reg)==29,len(reg)
save('RegressionSummary.json',dict(status='PASS_29_REGRESSIONS454',reports=reg))
patch=[]
for row in read(OUT/'SourceBaseline/Receipt.json'):
 rel=row['path'];old=(OUT/'SourceBaseline'/rel).read_text(encoding='utf-8-sig');new=(SRC/rel).read_text(encoding='utf-8-sig')
 patch.extend(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile='before/'+rel,tofile='after/'+rel))
(OUT/'SourceChanges.patch').write_text(''.join(patch),encoding='utf-8')
assert not any(line.startswith('+') and not line.startswith('+++') and line.rstrip('\n').endswith((' ','\t')) for line in patch)
limitations=['Native clean first turn leaves 34 eggs/34 crates; local leaves28/21. Exact later random refill, cascade/contact priorities and power births remain open.','Native clean A01 failed after 16+5 Continue moves; successful A02 used three owned starters plusowned tools. Local eight-move no-stock clear is automated; this is not human difficulty parity.','Existing approved artwork is reused, not a pixel copy of the reference.','Isolated preview qualification does not establish main-app integration. Main phone app337/profile/backend/catalog are untouched. Earlier Review 426 tutorial gaps remain open.','Level 43 has not started; Level 42 awaits owner review.']
save('Findings.json',dict(status='PASS_REVIEW454_WITH_REFERENCE_CASCADE_GAP',level=42,native=n,device=d,apkSHA256=b['apkSha256'],limitations=limitations))

summary=f'''Level 42 — falling eggs and fixed plain crates

Level 41 is approved. Level 42 keeps the full 9-column × 10-row board, 90 active cells, 16 moves, 40 eggs, 40 crates and seed 358042. All ten ordinary opening colors now match the clean reference attempt. Three powers selected from owned inventory in a separate assisted retry have been removed from the default opening.

The right-hand plain wooden crates now break with one hit and stay fixed. The left-hand eggs fall into cleared spaces and cannot be swapped. Refill enters from above the top edge or through an open diagonal path; it is never created below a fixed obstacle. A sealed pocket may remain empty while crates block every valid entry. Such pockets are visible in the reference. Native verification independently checks reachability for every vacancy and requires all 90 cells to fill after the obstacles are gone.

Approved ivory/gold/purple egg artwork, cracked shells, six fragment resources and plain wooden crate art are retained. Level 42 now uses the approved Level 41 shell motion: wider bilateral spread, independent rotation, a longer fall and later fade. The mean shell drop between 0.12 and 0.86 seconds is {n['shellDrop']:.2f} cells; wood drops {n['woodDrop']:.2f} cells in its corresponding test. Stationary impact accents retire before 0.6 seconds, and fragments retire completely. Both kinds stay clipped to the board. Assets are warmed before the first hit. The header presents egg then crate objectives, matching the reference.

Eggs and crates have already been introduced, so Level 42 does not repeat a tutorial. The exact prior definition preserves its three starters, two-hit falling crates, fixed eggs and previous refill for saved attempts. The older pre-integration definition also remains recoverable. Approved Level 41 is unchanged.

Verification: {n['checks']} native Unity2022 checks, four actual GPU stage captures and zero engine errors. All 29 regression suites pass. The Android test build has zero errors and warnings. Physical realme: {d['frames']} audited frames; actual Android outside-board rejection and first vertical swipe, then normal-speed GameplayScreen handlers for the remaining checked route. All 40 eggs and40 crates cleared in {d['actions']} moves with {n['routeMovesLeft']} left, without spending inventory. Retry passed. There were {d['eggMotions']} egg motions, {d['shellFrames']} shell frames, {d['lateShellFrames']} late shell frames and {d['woodFrames']} wood frames; zero audited runtime, HUD, material, bounds or text faults. The installed APK hash, prior resource and untouched fresh manual 42 opening were verified. The approved Level 41 QA app was archived and removed. Main app 337 / 0.9.170 and its saved progress remain intact.

The first damage wave clears exactly six eggs and six crates (40 to34 for each goal), matching the reference. This is verified in the model and the phone recording. After refill, additional local matches leave{n['firstEggs']} eggs and {n['firstCrates']} crates; the settled reference remains at 34/34. This remaining gap starts after the matching first contact. Exact random refill and subsequent cascade/contact priorities and power births remain unverified.

The clean native attempt failed after 16 initial plus 5 Continue moves. Its successful retry used three selected owned starters and owned tools, clearing in 11 board moves with 5 left. These separate attempts cannot be merged or compared to our automated eight-move no-stock clear as proof of human balance. Audio and human difficulty remain unverified. Source checks use Unity2022; the Android preview uses the previously qualified Unity6 clone. Isolated preview testing is not main-app integration. Earlier Review 426 tutorial gaps remain open. Level 42 awaits review; Level 43 has not started.

APK: E:\\HOTR_BuildTemp\\Review454\\GoldenHeart_GameplayReview454A.apk
SHA256: {b['apkSha256']}
'''
(OUT/'TEST_FINDINGS_AND_NEXT_STEPS.txt').write_text(summary,encoding='utf-8')
figures=[('Reference/Opening.png','Reference: clean opening, no starting powers'),('Phone/ManualOpening.png','Realme: fresh manual Level42'),('Reference/SelectedOwnedStarters.png','Separate assisted retry: owned starters selected'),('Reference/SealedPockets.png','Reference: legitimate sealed pockets below fixed crates'),('NativeObstacleStage0.png','Native GPU: complete opening'),('NativeObstacleStage1.png','Native GPU: contact crack'),('NativeObstacleStage2.png','Native GPU: shell and wood scatter'),('NativeObstacleStage3.png','Native GPU: late falling fragments'),('Phone/DestructionPeak.png','Realme: destruction during normal-speed playback'),('Phone/EggsFalling.png','Realme: eggs moving downward'),('Phone/FallingShells.png','Realme: late shell fragments'),('Phone/FallingWood.png','Realme: wooden fragments'),('Reference/AfterFirst.png','Reference first turn:34/34 remaining'),('Phone/AfterAndroidFirst.png','Local first turn:28/21; cascade gap remains'),('Phone/Final.png','Realme: both goals completed')]
for f,_ in figures:assert (OUT/f).exists(),f
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Level42 / Review454</title><style>body{margin:0;background:#eaf4fd;color:#183049;font:16px/1.6 system-ui}main{max-width:1060px;margin:auto;padding:28px}pre{white-space:pre-wrap;font:inherit}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:20px}figure{margin:0;padding:14px;background:white;border-radius:12px}img{width:100%;height:auto;max-height:800px;object-fit:contain}figcaption{font-weight:600}video{width:min(100%,400px)}</style><main><h1>Level42 — eggs, plain crates andfragments</h1><pre>'''+html.escape(summary)+'</pre><section>'+''.join('<figure><img src="'+html.escape(f)+'"><figcaption>'+html.escape(caption)+'</figcaption></figure>' for f,caption in figures)+'</section><p>Animation: <a href="Phone/DestructionSequence.mp4">realme destruction</a> · <a href="Reference/FirstCleanSequence.mp4">reference first clean turn</a>. Screenshot/recording overhead affects elapsed timing; these are not performance benchmarks.</p></main></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=ROOT/'Codex_Handoff/Documentation/454_LEVEL42_FALLING_EGGS_AND_FIXED_CRATES_REVIEW.md'
doc.write_text('# Level42 — falling eggs and fixed plain crates\n\n'+summary+'\nChanged source files: '+', '.join('`'+x['path']+'`' for x in read(OUT/'SourceBaseline/Receipt.json'))+'; new exact predecessor resource and metas, `LevelFortyTwo454Verification.cs`/meta and `Verification/Tools/Review454`. Approved artwork/GUIDs are retained.\n\nEvidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review454/Comparison.html), `ReferenceReview.json`, `NativeChecks.json`, `RegressionSummary.json`, `SourceCloneParity.json`, `DefinitionDiff.json`, phone/build receipts.\n',encoding='utf-8')
head=f'18 November review454 LEVEL42: Owner approved41 Review453 B. Retained full9x10/90 mask,16 moves,40 eggs/40 crates andseed358042. Restored all10 clean native colors;removed3 selected owned starters fromdefault. Falling eggs,fixed one-hit plain crates andtop-entry refill enabled. Approved41 shell scatter extended onlyto42;wood/crack/masks/retirement andegg-then-crate HUD verified. Sealed vacancies mustbe unreachable fromalltop-entry/diagonal paths;final90 cells fill. Exact prior andolder saved definitions recover;approved41 unchanged. Native{n["checks"]}/4GPU,29 regressions pass. Android errors0/warnings0. Realme:{d["frames"]} frames,clear8/8left andretry,40+40 contacts,zero audited faults. Installed hash/fresh manual 42 verified;QA41 archived/removed. Main/profile/catalog untouched. Native first34/34 versuslocal28/21 remains OPEN. Native clean failed;successful retry aided11/5 isnot difficulty parity. Exact RNG/refill/contact/power births/audio,human balance,main-app integration andReview 426 tutorial gaps remain open. Level42 IN_REVIEW;43 not started. See454_LEVEL42_FALLING_EGGS_AND_FIXED_CRATES_REVIEW.md andVerification/Evidence/GoldenHeart/Review454/Comparison.html.\n\n'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig')
 if 'review454 LEVEL42' not in s:s=s[:s.index('\n')+1]+'\n'+head+s[s.index('\n')+1:].lstrip('\n');p.write_text(s,encoding='utf-8')
print('PASS_REVIEW454:29 regressions,qualified physical preview anddocumented native cascade gap.')
