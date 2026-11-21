from pathlib import Path
import json,hashlib,html,difflib,ast,yaml
from PIL import Image
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review455';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(OUT/name).write_text(json.dumps(j,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildA/BuildReceipt.json');d=read(OUT/'Phone/DeviceChecks.json');m=read(OUT/'Phone/ManualChecks.json');i=read(OUT/'Phone/InstalledReceipt.json');c=read(OUT/'Phone/CleanupReceipt.json')
assert n['status']=='PASS_LEVEL43_NATIVE455' and n['engineErrors']==0 and n['gpuSamples']==4
assert (n['firstWaveEggHits'],n['firstWaveBedHits'])==(0,3) and n['shellDrop']>2 and n['leafDrop']>.8
assert b['status']=='PASS_ISOLATED_REVIEW455' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review455/GoldenHeart_GameplayReview455A.apk');assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL43_DEVICE455' and all(d[k] for k in ['finalWon','retryPassed','legacyResourcePassed','outsideBlockedPassed'])
assert (d['eggs'],d['eggHits'],d['beds'],d['bedHits'])==(36,36,36,36)
assert (d['firstEggs'],d['firstBeds'])==(n['firstEggs'],n['firstBeds'])
assert all(d[k]==0 for k in ['errors','exceptions','meshFaultFrames','hudMismatchFrames','boundsViolations','materialFaultFrames','textFaultFrames','introFrames'])
assert all(d[k]>0 for k in ['eggMotions','coveredEggFrames','coveredEggRoutes','bedFrames','leafFrames','intactFrames','crackedFrames','shellFrames','lateShellFrames','fallingEggFrames'])
assert m['status']=='MANUAL_LEVEL43_READY' and m['actions']==0 and (m['moves'],m['eggsRemaining'],m['bedsRemaining'])==(16,36,36)
assert c['mainPackageUnchanged'] and not c['mainDataTouched'] and c['retainedCurrent']=='com.heartoftherain.review455'
a=read(OUT/'Approved42.json');assert sha(SRC/'M47/Data/Levels/C01_L042.json')==a['levelJSONSHA256']

# Reuse only the pure metadata validator; do not execute the older report script.
previous=(ROOT/'Verification/Tools/Review454/WriteFindings.py').read_text(encoding='utf-8')
function=next(x for x in ast.parse(previous).body if isinstance(x,ast.FunctionDef) and x.name=='equivalent_single_sprite_metadata')
exec(compile(ast.Module(body=[function],type_ignores=[]),'<single-sprite metadata validator>','exec'))
files=[x['path'] for x in read(OUT/'SourceBaseline/Receipt.json') if not x['path'].startswith('Verification/')]
files+=['Resources/HOTR_LegacyLevels455/C01_L043.json','M46/Runtime/M46AtlasBank.cs','M47/Runtime/GameplayHUD.cs','M47/Runtime/PlaybackPreparationJob79.cs','M48/Runtime/AdvancedObstacleRulesPure.cs','M48/M48Chapter01Boards.asset','M48/M48GameplayUIAssets.asset']
for group in ['Review356','Review401','Review413']:
 files += [p.relative_to(SRC).as_posix() for p in (SRC/'Gameplay/Art'/group).rglob('*') if p.is_file() and (group=='Review413' or 'Egg' in p.name or 'egg' in p.name)]
parity=[];metadata=[]
for rel in dict.fromkeys(files):
 if sha(SRC/rel)!=sha(CLONE/rel):
  assert rel.endswith('.png.meta'),rel
  metadata.append(equivalent_single_sprite_metadata(SRC/rel,CLONE/rel))
 else:parity.append(dict(path=rel,sha256=sha(SRC/rel)))
assert sha(CLONE/'Verification/Review455/FourTileDeviceReview455.cs')==sha(ROOT/'Verification/Tools/Review455/FourTileDeviceReview455.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY455',files=parity,engineGeneratedMetadata=metadata))
prior=read(OUT/'SourceBaseline/M47/Data/Levels/C01_L043.json');now=read(SRC/'M47/Data/Levels/C01_L043.json')
assert all(prior[k]==now[k] for k in ['activeCells','obstacles','goals','tileSeed','movesProposal','spawnPoints','initialPowerUps'])
assert len(now['initialTiles'])==27 and now['initialPowerUps']==[]
save('DefinitionDiff.json',dict(status='PASS_RETAINED_LEVEL43_GEOMETRY455',unchanged=['full99-cell 9-column/11-row mask','16 moves','seed359043','36 egg and36 bed anchors andone-hit stages','36/36 goals','zero starting powers','approved egg/grass artwork andGUIDs'],changed={k:dict(before=prior.get(k),after=now.get(k)) for k in now if prior.get(k)!=now[k]},approved42Unchanged=True))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if j.get('status','').startswith('PASS_'):reg.append(dict(report=p.relative_to(OUT).as_posix(),status=j['status'],checks=j.get('checks')))
assert len(reg)==30,len(reg)
save('RegressionSummary.json',dict(status='PASS_30_REGRESSIONS455',reports=reg))
patch=[]
for row in read(OUT/'SourceBaseline/Receipt.json'):
 rel=row['path'];old=(OUT/'SourceBaseline'/rel).read_text(encoding='utf-8-sig');new=(SRC/rel).read_text(encoding='utf-8-sig');patch.extend(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile='before/'+rel,tofile='after/'+rel))
(OUT/'SourceChanges.patch').write_text(''.join(patch),encoding='utf-8');assert not any(x.startswith('+') and not x.startswith('+++') and x.rstrip('\n').endswith((' ','\t')) for x in patch)
limitations=['Native first turn settles at35 eggs/32 beds; local36/33. Initial three-bed contact matches; later random refill, cascade/contact priorities andpower births remain unproven.','Native16-move/0-left clear usedone owned Book shuffle; local14-move/2-left no-stock clear is automated, not human difficulty evidence.','Approved green beds andornate ivory/gold/purple eggs are original artwork adaptations, not pixel copies of the reference.','Main phone app337/profile/backend/catalog are untouched; isolated qualification does not establish main-app integration. Earlier Review426 tutorial gaps remain open.','Level43 awaits owner review; Level44 has not started.']
save('Findings.json',dict(status='PASS_REVIEW455_WITH_REFERENCE_CASCADE_GAP',level=43,native=n,device=d,apkSHA256=b['apkSha256'],limitations=limitations))
save('ObstacleComparison.json',dict(level=43,obstacles=[dict(family='egg',design='Approved original ivory/gold/purple intact and cracked egg; native simplified gold/white/purple shape is not copied.',function='One hit collects once. Falls into lower slots behind intact beds. Cannot be swapped.',destruction='Brief crack followed by six independent shell resources; dense contact waves use three pieces per egg.',debris='Bilateral motion, rotation, late fade and bounded1.08-second lifetime; board masked.',remaining='Exact random-refill cascades and audio remain unverified.'),dict(family='violet',design='Approved connected green bed adapts the native connected purple plant bank; shared edges have no transparent gaps.',function='One hit clears one bed. Fixed destination cell; permits egg/tile transit behind it without receiving damage.',destruction='Individual green leaves replace the old stationary purple-petal halo.',debris='Three moving leaves per contact, reduced to two in dense waves; tumble, descend andfade over0.82 seconds; board masked.',remaining='Original green artwork intentionally differs from native purple plants.')]))
summary=f'''Level 43 — falling eggs and covered grass transit

Level 42 is approved. Level 43 retains the full 9-column × 11-row board, 99 cells, 16 moves, 36 one-hit eggs, 36 one-hit beds, 27 ordinary tiles and seed359043. All 27 opening colors now match the saved reference. No starting powers or owned Book are granted.

The reference recording shows existing eggs and tiles descending behind intact bed rows into lower vacancies. Our earlier definition treated beds as solid ceilings and created replacement gems below them. The new opt-in eggBedTransportVersion455=1 uses the existing top-fed covered-lane compaction, keeps bed cells fixed, and retains the identity of each falling egg. New IDs enter only above the top edge. Moving egg and tile bodies render beneath the connected grass surface. A controlled test verifies an existing egg descending from row7 to row2 behind four unchanged bed cells without a move debit. All99 cells remain occupied after settlement.

Approved joined green beds replace the old separated purple cut-outs for this new definition. The grass mesh has exactly36 cells/144 vertices and no gaps at shared cell boundaries. Beds clear only when hit, not when a body passes behind them. Egg shells use the approved wider bilateral scatter, independent rotation and later fade. Leaves travel in separate arcs and tumble downward. The mean shell fall is {n['shellDrop']:.2f} cells between0.12 and0.86 seconds; leaves descend {n['leafDrop']:.2f} cells between0.12 and0.72 seconds. Both fade, retire completely and retain board masks. Contact glints do not linger. Original art, shaders, palettes andGUIDs are retained.

Known eggs and beds do not repeat a tutorial. The exact previous definition still resolves its fixed eggs, solid bed behavior, old art and internal refill; the older pre-integration definition also remains recoverable. Approved Level 42 is unchanged. The new transport revision rejects unsupported versions and other level geometries.

Verification: {n['checks']} native Unity2022 checks, four actual GPU stages and zero engine errors. All30 regression suites pass, including Levels41/42, Level27 transport and saved definitions. Android build: zero errors andwarnings. Physical realme: {d['frames']} audited frames, actual OS outside-board rejection and first vertical swipe, then normal-speed GameplayScreen handlers for the remaining checked route. The board cleared in {d['actions']} moves with {n['routeMovesLeft']} left; all36 eggs and36 beds collected once, with stock3 for each tool preserved. Retry passed. The phone recorded {d['eggMotions']} egg motions, {d['coveredEggRoutes']} covered egg paths, {d['coveredEggFrames']} frames of bodies under the beds, {d['leafFrames']} leaf frames and {d['shellFrames']} shell frames. Zero audited runtime, mesh, HUD, bounds, material or text faults. Installed APK, source/clone resources and fresh manual43 opening were verified. The approved Level 42 QA app was archived and removed. Main app337 /0.9.170, its profile and backend catalog remain untouched.

Reference qualification: the first damage wave clears three beds and no eggs, matching native36/33. After later refill, the reference settles at35 eggs/32 beds; ours settles at{n['firstEggs']}/{n['firstBeds']}. Exact random refill, later cascade/contact priorities and power births remain open. The native win took16 board moves with one owned Book and zero moves left; our14-move no-stock route is automated. These do not prove human difficulty parity. Audio and main-app integration remain unverified. Source checks use Unity2022; Android uses the previously qualified Unity6 clone. Earlier Review426 tutorial gaps remain open. Level43 awaits review; Level44 has not started.

APK: E:\\HOTR_BuildTemp\\Review455\\GoldenHeart_GameplayReview455A.apk
SHA256: {b['apkSha256']}
'''
for a,z in {'andGUIDs':'and GUIDs','All99':'All 99','All30':'All 30','all36':'all 36','and36':'and 36','andwarnings':'and warnings','seed359043':'seed 359043','between0.12':'between 0.12','and0.86':'and 0.86','and0.72':'and 0.72','row7':'row 7','row2':'row 2','exactly36':'exactly 36','stock3':'stock 3','manual43':'manual 43','app337 /0.9.170':'app 337 / 0.9.170','native36/33':'native 36/33','at35':'at 35','at{':'at {','took16':'took 16','our14':'our 14','Level43 awaits':'Level 43 awaits','Level44 has':'Level 44 has','Levels41/42':'Levels 41/42','Level27':'Level 27','Review426':'Review 426'}.items():summary=summary.replace(a,z)
(OUT/'TEST_FINDINGS_AND_NEXT_STEPS.txt').write_text(summary,encoding='utf-8')
figures=[('Reference/Opening.png','Reference opening:36 eggs and36 beds'),('Phone/ManualOpening.png','Realme: fresh manual Level43'),('NativeObstacleStage0.png','Native GPU: full board andjoined bed geometry'),('NativeObstacleStage1.png','Native GPU: contact crack andleaves'),('NativeObstacleStage2.png','Native GPU: separate moving shell andleaf pieces'),('NativeObstacleStage3.png','Native GPU: late falling/fading shells'),('Phone/DestructionPeak.png','Realme: destruction andmoving pieces'),('Phone/EggsFalling.png','Realme: existing eggs descend'),('Phone/FallingLeaves.png','Realme: scattering bed leaves'),('Phone/FallingShells.png','Realme: late shell pieces'),('Reference/AfterFirst.png','Reference first settlement:35/32'),('Phone/AfterAndroidFirst.png','Local first settlement:36/33; documented RNG gap'),('Phone/Final.png','Realme: all72 obstacles collected'),('Reference/NativeWin.png','Native win usedone owned Book')]
for f,_ in figures:assert (OUT/f).exists(),f
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Level43 / Review455</title><style>body{margin:0;background:#eaf4fd;color:#183049;font:16px/1.6 system-ui}main{max-width:1060px;margin:auto;padding:28px}pre{white-space:pre-wrap;font:inherit}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:20px}figure{margin:0;padding:14px;background:white;border-radius:12px}img{width:100%;height:auto;max-height:800px;object-fit:contain}figcaption{font-weight:600}</style><main><h1>Level43 — eggs and covered grass transit</h1><pre>'''+html.escape(summary)+'</pre><section>'+''.join('<figure><img src="'+html.escape(f)+'"><figcaption>'+html.escape(t)+'</figcaption></figure>' for f,t in figures)+'</section><p>Clips: <a href="Phone/DestructionSequence.mp4">realme</a> · <a href="Reference/FirstSequence.mp4">reference first turn</a>. Capture overhead affects elapsed timing; these are not performance benchmarks.</p></main></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=ROOT/'Codex_Handoff/Documentation/455_LEVEL43_EGGS_AND_COVERED_GRASS_TRANSIT_REVIEW.md';doc.write_text('# Level43 — eggs and covered grass transit\n\n'+summary+'\nChanged files: '+', '.join('`'+x['path']+'`' for x in read(OUT/'SourceBaseline/Receipt.json'))+'; new exact predecessor resource/metas, `LevelFortyThree455Verification.cs`/meta and `Verification/Tools/Review455`. No artwork or GUID replacements.\n\nEvidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review455/Comparison.html), `ReferenceReview.json`, `NativeChecks.json`, `RegressionSummary.json`, `SourceCloneParity.json`, `DefinitionDiff.json`, phone/build receipts.\n',encoding='utf-8')
head=f'18 November review455 LEVEL43: Owner approved42 Review454 A. Retained full9x11/99 mask,16 moves,36 eggs/36 beds,27 ordinary tiles,seed359043 andno starters. All27 native colors mapped. Scoped covered-bed transport uses real upper eggs/tiles andtop-only births; beds stay fixed andmoving carriers render behind them. Approved connected green art andfalling leaves/egg shells enabled;exact prior/older attempts recover. Approved42 unchanged. Native{n["checks"]}/4GPU,30 regressions pass. Android errors0/warnings0. Realme:{d["frames"]} frames,clear14/2left andretry,36+36 contacts,zero audited faults. Installed hash/fresh manual43 verified;QA42 archived/removed;main/profile/catalog untouched. Initial0 eggs/3 beds contact matches;settled native35/32 versuslocal36/33 remains OPEN. Native aided16/0 versuslocal clean14/2 isnot human balance parity. Exact RNG/refill/contact/power births/audio,main-app integration andReview426 tutorial gaps remain open. Level43 IN_REVIEW;44 not started. See455_LEVEL43_EGGS_AND_COVERED_GRASS_TRANSIT_REVIEW.md andVerification/Evidence/GoldenHeart/Review455/Comparison.html.\n\n'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig')
 if 'review455 LEVEL43' not in s:s=s[:s.index('\n')+1]+'\n'+head+s[s.index('\n')+1:].lstrip('\n');p.write_text(s,encoding='utf-8')
print('PASS_REVIEW455:30 regressions,qualified physical preview anddocumented cascade gap.')
