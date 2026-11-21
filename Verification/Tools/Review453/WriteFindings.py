from pathlib import Path
import json,hashlib,html,difflib,yaml
from PIL import Image
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review453';CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(OUT/name).write_text(json.dumps(j,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
n=read(OUT/'NativeChecks.json');b=read(OUT/'BuildB/BuildReceipt.json');d=read(OUT/'Phone/DeviceChecks.json');m=read(OUT/'Phone/ManualChecks.json');i=read(OUT/'Phone/InstalledReceipt.json');c=read(OUT/'Phone/CleanupReceipt.json')
assert n['status']=='PASS_LEVEL41_NATIVE453' and n['engineErrors']==0 and n['gpuSamples']==4 and n['fragmentDrop']>1.3
assert b['status']=='PASS_ISOLATED_REVIEW453' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review453/GoldenHeart_GameplayReview453B.apk');assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL41_DEVICE453' and d['finalWon'] and d['retryPassed'] and d['legacyResourcePassed'] and d['introPassed'] and d['introVisibleSeconds']>=7
assert (d['eggs'],d['eggHits'])==(63,63) and d['firstEggs']==n['firstEggs']
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','materialFaultFrames','textFaultFrames'])
assert all(d[k]>0 for k in ['eggMotions','intactFrames','crackedFrames','shellFrames','lateShellFrames','fallingEggFrames','introFrames'])
assert m['status']=='MANUAL_LEVEL41_READY' and m['actions']==0 and (m['moves'],m['eggsRemaining'])==(18,63) and m['introPassed']
assert c['mainPackageUnchanged'] and not c['mainDataTouched'] and c['retainedCurrent']=='com.heartoftherain.review453'
a=read(OUT/'Approved40.json');assert sha(SRC/'M47/Data/Levels/C01_L040.json')==a['levelJSONSHA256']
files=[x['path'] for x in read(OUT/'SourceBaseline/Receipt.json') if not x['path'].startswith('Verification/')]+['Resources/HOTR_LegacyLevels453/C01_L041.json','M46/Runtime/BoardModel.cs','M46/Runtime/BoardPresentation.cs','M46/Runtime/M46AtlasBank.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/GameplayHUD.cs','M47/Runtime/PlaybackPreparationJob79.cs','M48/Runtime/AdvancedObstacleRulesPure.cs','M48/M48Chapter01Boards.asset','M48/M48GameplayUIAssets.asset']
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
 return dict(path=source.relative_to(SRC).as_posix(),sourceSHA256=sha(source),cloneSHA256=sha(clone),guid=a['guid'],status='PASS_IDENTICAL_TEXTURE_SETTINGS_AND_GUID',qualification='Qualified Unity6 clone adds full-texture single-sprite subasset records andplatform serialization4;source Unity2022 retains serialization3. All other import settings are identical. Runtime atlas bank reads the identical PNG texture.')
parity=[];metadataParity=[]
for rel in files:
 if sha(SRC/rel)!=sha(CLONE/rel):
  assert rel.endswith('.png.meta'),rel
  metadataParity.append(equivalent_single_sprite_metadata(SRC/rel,CLONE/rel))
 else:parity.append(dict(path=rel,sha256=sha(SRC/rel)))
assert sha(CLONE/'Verification/Review453/FourTileDeviceReview453.cs')==sha(ROOT/'Verification/Tools/Review453/FourTileDeviceReview453.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY453',files=parity,engineGeneratedMetadata=metadataParity))
prior=read(OUT/'SourceBaseline/M47/Data/Levels/C01_L041.json');now=read(SRC/'M47/Data/Levels/C01_L041.json')
assert all(prior[k]==now[k] for k in ['activeCells','obstacles','goals','tileSeed','movesProposal'])
save('DefinitionDiff.json',dict(status='PASS_RETAINED_LEVEL41_GEOMETRY453',unchanged=['81-cell full9x9 mask','18 moves','seed356041','63 one-hit egg anchors','63-egg goal','no starting powers','approved intact/cracked/six-fragment artwork andGUIDs'],changed={k:dict(before=prior.get(k),after=now.get(k)) for k in now if prior.get(k)!=now[k]},approved40Unchanged=True))
reg=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 j=read(p)
 if 'status' in j and j['status'].startswith('PASS_'):reg.append(dict(report=p.relative_to(OUT).as_posix(),status=j['status'],checks=j.get('checks')))
assert len(reg)==28,len(reg)
save('RegressionSummary.json',dict(status='PASS_28_REGRESSIONS453',reports=reg))
patch=[]
for row in read(OUT/'SourceBaseline/Receipt.json'):
 rel=row['path'];old=(OUT/'SourceBaseline'/rel).read_text(encoding='utf-8-sig');new=(SRC/rel).read_text(encoding='utf-8-sig');patch.extend(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile='before/'+rel,tofile='after/'+rel))
(OUT/'SourceChanges.patch').write_text(''.join(patch),encoding='utf-8');assert not any(line.startswith('+') and not line.startswith('+++') and line.rstrip('\n').endswith((' ','\t')) for line in patch)
save('Findings.json',dict(status='PASS_REVIEW453_WITH_REFERENCE_CASCADE_GAP',level=41,approval='Level40 approved byowner;Level41 IN_REVIEW',native=n,device=d,apkSHA256=b['apkSha256'],limitations=['Native first match leaves43 eggs;local leaves58. Later refill/RNG/contact priorities andegg-chain/power-birth parity are unproven.','Native ten moves/eightleft usedone ownedCannon;local nine moves/nineleft usedno stock. Neither is human difficulty evidence.','Approved original ivory/gold/purple art is reused;not a pixel copy of the reference.','Main app/profile/backend/catalog untouched;Review426 tutorial gaps inearlier levels remain open.','Level42 not started.']))
summary=f'''Level 41 — falling eggs and shell scatter

Level 40 is approved. Level 41 retains the full 9×9 board, 81 cells, 18 moves, 63 one-hit eggs, 18 ordinary opening cells and seed 356041. All 18 opening colors now match the reference. No starting power-up or owned Cannon is granted.

Eggs now fall into cleared spaces and remain unswappable. Refill enters from the top. The exact previous definition preserves its fixed-egg rules, refill and colors for saved attempts; older definitions also remain recoverable. The first-encounter card explains adjacent matches, power-up hits and falling. Localized text is provided for five languages; the Russian card was verified on the phone for seven visible foreground seconds. Retry skips the card.

The obstacle uses the approved ivory, gold and purple intact/cracked artwork and six matching shell fragments. The first phone capture exposed excessive overlap with the cracked egg and fading before the fragments had spread. Final build B gives Level 41 larger fragments, wider arcs and a later fade. The original artwork, GUIDs and older levels' effects remain unchanged.

Fragments scatter to both sides, rotate and fall independently. Between the 0.12-second and 0.86-second samples, the mean drop is {n['fragmentDrop']:.2f} cells. At 0.8 seconds, fragment opacity is {n['newAlphaAtPoint8']:.2f}, compared with {n['legacyAlphaAtPoint8']:.2f} before the refinement. They retire by 1.08 seconds. The stationary contact glint ends by 0.24 seconds. Dense phases use three fragments per egg to limit clutter. All shell resources load before first contact, and fragments remain clipped to the board.

Verification: {n['checks']} native Unity 2022 checks, four actual GPU stage samples and zero engine errors; all 28 regression suites pass. Android build: zero errors and warnings. The realme check audited {d['frames']} frames. It used actual Android input for the outside-board rejection and first blue swipe, then normal-speed gameplay handlers for the remaining checked route. The board cleared in {d['actions']} moves with {n['routeMovesLeft']} left, then passed retry. It recorded 63 egg contacts/collections, {d['eggMotions']} egg motions, {d['shellFrames']} shell frames and {d['lateShellFrames']} late-fade frames. No audited runtime, HUD, material, bounds or text faults occurred. The installed APK hash, legacy resource and fresh manual opening were verified. The approved Level 40 test app was archived and uninstalled after qualification. Main app 337 / 0.9.170, its profile and the backend catalog are preserved.

The reference's first match leaves 43 eggs; ours leaves {n['firstEggs']}. The recording includes several cascades and does not establish a special egg-chain or hidden grant rule. Exact refill, random generation, contact priorities and power-up birth parity remain open. The reference cleared in ten moves with one owned Cannon; our nine-move route uses no boosters. These automated results do not establish human difficulty. Level 41 remains IN_REVIEW; Level 42 has not started. Earlier Review 426 tutorial gaps remain open.

APK: E:\\HOTR_BuildTemp\\Review453\\GoldenHeart_GameplayReview453B.apk
SHA256: {b['apkSha256']}
'''
(OUT/'TEST_FINDINGS_AND_NEXT_STEPS.txt').write_text(summary,encoding='utf-8')
figures=[('Reference/Opening.png','Reference opening'),('Phone/ManualOpening.png','Realme fresh manual41'),('Phone/EggIntroduction.png','Realme seven-second egg explanation'),('NativeEggStage0.png','Native GPU: ivory/gold/purple eggs'),('NativeEggStage1.png','Native GPU: cracked shell'),('NativeEggStage2.png','Native GPU: six different scattering pieces'),('NativeEggStage3.png','Native GPU: late falling/fading pieces'),('PhoneA/FallingShells.png','Earlier phone build: fragments faded too early'),('Phone/ShellFlightPeak.png','Final phone build: wider,more visible scatter'),('Phone/ShellScatter.png','Realme: shell scatter'),('Phone/FallingShells.png','Realme: late fragments'),('Phone/EggsFalling.png','Realme: eggs falling'),('Phone/AfterAndroidFirst.png','Local first checkpoint;cascade gap documented'),('Reference/AfterFirst.png','Native first checkpoint'),('Phone/Final.png','Realme all63 eggs cleared')]
for f,_ in figures:assert (OUT/f).exists(),f
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Level41 / Review453</title><style>body{margin:0;background:#eaf4fd;color:#183049;font:16px/1.6 system-ui}main{max-width:1060px;margin:auto;padding:28px}pre{white-space:pre-wrap;font:inherit}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:20px}figure{margin:0;padding:14px;background:white;border-radius:12px}img{width:100%;height:auto;max-height:800px;object-fit:contain}figcaption{font-weight:600}</style><main><h1>Level41 — eggs andshell fragments</h1><pre>'''+html.escape(summary)+'</pre><section>'+''.join('<figure><img src="'+html.escape(f)+'"><figcaption>'+html.escape(caption)+'</figcaption></figure>' for f,caption in figures)+'</section><p>Animation clips: <a href="Phone/EggBreakSequence.mp4">final realme egg destruction</a> ? <a href="Reference/EggBreakSequence.mp4">reference first cascade</a>. Capture overhead affects elapsed timing; these clips are not a performance benchmark.</p></main></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')
doc=ROOT/'Codex_Handoff/Documentation/453_LEVEL41_FALLING_EGGS_AND_SHELL_SCATTER_REVIEW.md';doc.write_text('# Level41 — falling eggs andshell scatter\n\n'+summary+'\nChanged files: '+', '.join('`'+x['path']+'`' for x in read(OUT/'SourceBaseline/Receipt.json'))+';new exact predecessor resource,`LevelFortyOne453Verification.cs`/meta and`Verification/Tools/Review453` QA tools. Gameplay art andallGUIDs retained;only new41 gets wider,larger,later-fading fragments.\n\nEvidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review453/Comparison.html),`ReferenceReview.json`,`NativeChecks.json`,`RegressionSummary.json`,`SourceCloneParity.json`,`DefinitionDiff.json`,phone/build receipts.\n',encoding='utf-8')
head=f'18 November review453 LEVEL41: Owner approved40 Review452 A. Exact native9x9/81 cells,18 moves,63 eggs,18 ordinary cells,seed356041 andno starters retained. Corrected all18 colors;enabled falling eggs andtop-entry refill. Seven-second scoped egg introduction explains adjacency,power contact andgravity;retry skips. Approved ivory/gold/purple intact/cracked/six-fragment art retained. Native{n["checks"]}/4GPU verifies independent bilateral scatter,rotation,over-one-cell late drop,fade/mask/retirement andwarmup;28 regressions pass. Android errors0/warnings0. Realme:{d["frames"]} frames,checked clear9/9left andretry,63 contacts,gravity/tutorial/shell phases visible;zero audited faults. Installed/resource hashes/fresh manual41 verified;QA40 archived/removed. Main/profile/catalog untouched. Native first43 versus local58 eggs remains OPEN;no special chain/grant inferred. Native aided10/8 versus local9/9 is not human balance parity. Exact refill/RNG/contact/power births,main-app integration andReview426 tutorial gaps remain open. Level41 IN_REVIEW;42 not started. See453_LEVEL41_FALLING_EGGS_AND_SHELL_SCATTER_REVIEW.md andVerification/Evidence/GoldenHeart/Review453/Comparison.html.\n\n'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig');assert 'review453 LEVEL41' not in s;s=s[:s.index('\n')+1]+'\n'+head+s[s.index('\n')+1:].lstrip('\n');p.write_text(s,encoding='utf-8')
print('PASS_REVIEW453:28 regressions,qualified physical preview,effects evidence anddocumented native cascade gap.')
