from pathlib import Path
import json,hashlib,html,difflib,ast,yaml
from PIL import Image
R=Path(__file__).resolve().parents[3];S=R/'Unity/Assets/HeartOfTheRain';O=R/'Verification/Evidence/GoldenHeart/Review458';C=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,j):(O/name).write_text(json.dumps(j,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
n=read(O/'NativeChecks.json');b=read(O/'BuildC/BuildReceipt.json');d=read(O/'Phone/DeviceChecks.json');m=read(O/'Phone/ManualChecks.json');i=read(O/'Phone/InstalledReceipt.json');c=read(O/'Phone/CleanupReceipt.json')
assert n['status']=='PASS_LEVEL45_NATIVE458' and n['engineErrors']==0 and n['gpuSamples']==3
assert (n['eggs'],n['wards'],n['floorCells'])==(63,2,81) and n['interceptions']>0
assert b['status']=='PASS_ISOLATED_REVIEW458' and b['errors']==b['warnings']==0
apk=Path('E:/HOTR_BuildTemp/Review458/GoldenHeart_GameplayReview458C.apk');assert sha(apk)==b['apkSha256']==i['apkSHA256']
assert d['status']=='PASS_LEVEL45_DEVICE458' and all(d[k] for k in ['finalWon','retryPassed','legacyResourcePassed','outsideBlockedPassed'])
assert d['actions']==n['routeActions'] and (d['eggs'],d['eggHits'],d['wards'],d['wardHits'],d['floorCells'])==(63,63,2,6,81)
assert all(d[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames','introFrames'])
assert all(d[k]>0 for k in ['eggMotions','wardFrames','threadFrames','retirementFrames','absorbFrames','pauseFrames','floorFrames','interceptions','shellFrames','lateShellFrames','fallingEggFrames'])
assert abs(d['cellPixels']-d['expectedCellPixels'])<.05 and abs(m['cellPixels']-m['expectedCellPixels'])<.05
assert abs(d['cellPixels']-75.11111)<.05
touch=read(O/'Phone/OutsideTouchReceipt.json');assert 0<=touch['actualX']<touch['width'] and 0<=touch['actualY']<touch['height']
save('CellScaleProof.json',dict(status='PASS_STABLE_GAMEPLAY_CELL_SIZE458',actualPixels=d['cellPixels'],expectedOriginalNineColumnPixels=d['expectedCellPixels'],priorEightColumnFitCalculatedPixels=84.5,priorEnlargementPercent=12.5,activeColumns=8,layoutColumns=9,regularTileAndObstacleArtScaleUnchanged=True,removedCellsRemainAbsent=True,actualViewportTouch=touch))
assert m['status']=='MANUAL_LEVEL45_READY' and m['actions']==0 and (m['moves'],m['eggsRemaining'],m['wardsRemaining'],m['floorRemaining'])==(20,63,2,81)
assert c['mainPackageUnchanged'] and not c['mainDataTouched'] and c['retainedCurrent']=='com.heartoftherain.review458'
before=read(O/'SourceBaseline/M47/Data/Levels/C01_L045.json');now=read(S/'M47/Data/Levels/C01_L045.json')
for key in ['movesProposal','tileSeed','goals','obstacles','fallingEggs','laserPowerBarriers','guardianSealVersion442','guardianRayDirection452','floorTransportVersion']:assert before[key]==now[key],key
assert before['columns']==9 and now['columns']==8 and now['rows']==11
assert len(now['activeCells'])==83 and len(now['initialTiles'])==14 and len(now['coveredFloorCells'])==2
expected={(x,y) for y in range(11) for x in range(8) if x!=0 or y not in [4,7,8,9,10]}
assert {(p['x'],p['y']) for p in now['activeCells']}==expected
assert {(p['x'],p['y']) for p in before['activeCells']}-expected=={(8,9),(8,10)}
assert all(p['x']<8 for key in ['initialTiles','spawnPoints','coveredFloorCells'] for p in now[key])
assert sha(S/'M47/Data/Levels/C01_L044.json')==read(O/'Approved44.json')['levelJSONSHA256']
ref=read(R/'Verification/Evidence/GoldenHeart/Review457/ReferenceReview.json')
assert (ref['native']['columns'],ref['native']['rows'],ref['native']['activeCells'])==(8,11,83)
save('ReferenceMaskMatch.json',dict(status='PASS_NATIVE_MASK_MATCH458',reference='Review457/ReferenceReview.json',referenceSHA256=sha(R/'Verification/Evidence/GoldenHeart/Review457/ReferenceReview.json'),columns=8,rows=11,activeCells=83,removedCells=[[8,9],[8,10]],inactiveLeftCells=[[0,y] for y in [4,7,8,9,10]],initialCoveredSeeds=[[0,0],[0,1]],tileAndSpawnEntriesRemoved=True,qualification='This closes the two-cell geometry discrepancy. It does not establish later RNG, targeting, aided-reference or human-balance parity.'))
save('DefinitionDiff.json',dict(status='PASS_GEOMETRY_CORRECTION458',unchanged=['20 moves','seed361045','all63 egg anchors','both three-hit seal anchors','63/2/81 goals','all14 native corridor colors','falling eggs,Guardian rays andfloor timing','approved art/materials/GUIDs'],changed={k:dict(before=before.get(k),after=now.get(k)) for k in now if before.get(k)!=now[k]}))
old=(R/'Verification/Tools/Review454/WriteFindings.py').read_text(encoding='utf-8');f=next(x for x in ast.parse(old).body if isinstance(x,ast.FunctionDef) and x.name=='equivalent_single_sprite_metadata');SRC=S;exec(compile(ast.Module(body=[f],type_ignores=[]),'<single-sprite metadata validator>','exec'))
files=[j['path'] for j in read(O/'SourceBaseline/Receipt.json') if not j['path'].startswith('Verification/')]
files+=['Resources/HOTR_LegacyLevels458/C01_L045.json','Resources/HOTR_LegacyLevels457/C01_L045.json','M46/Runtime/BoardPresentation.cs','M46/Runtime/M46AtlasBank.cs','M46/Runtime/LaserBarrier401.cs','M46/Runtime/GuardianImpactClock442.cs','M47/Runtime/CoveredFloorVisual255.cs','M47/Runtime/ConnectedFloorSurface407.cs','M47/Runtime/GameplayHUD.cs','M47/Runtime/PlaybackPreparationJob79.cs','M48/M48Chapter01Boards.asset','M48/M48GameplayUIAssets.asset']
for group in ['Review356','Review401','Review407','Review442']:
 files += [p.relative_to(S).as_posix() for p in (S/'Gameplay/Art'/group).rglob('*') if p.is_file() and (group in ['Review407','Review442'] or 'egg' in p.name.lower())]
parity=[];metadata=[]
for rel in dict.fromkeys(files):
 if sha(S/rel)!=sha(C/rel):
  assert rel.endswith('.png.meta'),rel
  metadata.append(equivalent_single_sprite_metadata(S/rel,C/rel))
 else:parity.append(dict(path=rel,sha256=sha(S/rel)))
assert sha(C/'Verification/Review458/FourTileDeviceReview458.cs')==sha(R/'Verification/Tools/Review458/FourTileDeviceReview458.cs')
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY458',files=parity,engineGeneratedMetadata=metadata))
reg=[]
for p in sorted((O/'Regressions').rglob('*.json')):
 j=read(p)
 if j.get('status','').startswith('PASS_'):reg.append(dict(report=p.relative_to(O).as_posix(),status=j['status'],checks=j.get('checks')))
assert len(reg)==32,len(reg)
save('RegressionSummary.json',dict(status='PASS_32_REGRESSIONS458',reports=reg))
patch=[]
for row in read(O/'SourceBaseline/Receipt.json'):
 rel=row['path'];a=(O/'SourceBaseline'/rel).read_text(encoding='utf-8-sig');z=(S/rel).read_text(encoding='utf-8-sig');patch.extend(difflib.unified_diff(a.splitlines(True),z.splitlines(True),fromfile='before/'+rel,tofile='after/'+rel))
(O/'SourceChanges.patch').write_text(''.join(patch),encoding='utf-8');assert not any(x.startswith('+') and not x.startswith('+++') and x.rstrip('\n').endswith((' ','\t')) for x in patch)
summary=f'''Level 45 — upper-right board correction

The two extra upper-right cells were real level-data additions from the earlier nine-column adaptation. They were not a clipping or rendering artifact. Removed (8,9) and (8,10), their two ordinary tiles, two covered-floor entries and the extra column spawn point. The board bounds are now 8 columns × 11 rows with 83 active cells, matching the native Level 45 mask. The five left-side cutouts remain unchanged. Other levels retain their existing layouts.

The narrower board initially auto-enlarged its cells by 12.5% because camera fitting divided the available width by 8 instead of 9. Gameplay fitting now keeps the original nine-column visual scale without changing the eight-column active geometry. Actual device cell pitch is {d['cellPixels']:.3f} pixels, matching the original {d['expectedCellPixels']:.3f} pixels. Tiles, obstacles and effects retain their previous size; the eight-column board is centered with more side space. Touch and objective-flight coordinates use the same camera.

The two native bottom-left seeds still start empty. Floor coverage starts at two cells instead of four, so all 81 floor targets remain valid. The 20 moves, seed 361045, 63 one-hit eggs, both three-hit seals, all 14 native corridor colors and the existing power/floor mechanics are unchanged. The generated board surface, mask, connected floor mesh, ray length and touch bounds follow the corrected dimensions; this is a data and geometry correction rather than hiding tiles. The first APK exposed a production renderer guard that only accepted nine columns. ActiveBoardVisual281 now permits the exact 83-cell Level 45 definition while retaining its previous restrictions for other boards. The final native check constructs both production surfaces and reads back every active/cutout mask cell on the GPU. The failed first APK/report is retained separately; all final device results refer to Build C.

Saved attempts retain their exact previous definitions and checkpoints. Both earlier 85-cell revisions still recover their own generated surface and mask instead of using the current board. The older pre-integration definition also resolves. Approved art, materials and GUIDs are preserved. Level 44 is unchanged.

Tests: {n['checks']} native Unity 2022 checks and three GPU stages, with zero engine errors. All 32 regression suites pass. Android build reports zero errors and warnings. The physical realme passed {d['frames']} audited frames: an actual OS tap in the visible right margin outside the corrected board changed nothing; the first ordinary swipe matched the checked model. Normal-speed GameplayScreen handlers then cleared all objectives in {d['actions']} moves with {n['routeMovesLeft']} left, using no owned tools or Continue. Four power absorptions, egg fall, shell scatter, seal retirement, floor spreading and retry passed. Zero audited runtime, HUD, bounds, terrain-mesh, material or text faults. The installed APK hash is verified and the phone is left at a fresh manual Level 45 opening. The superseded Review 457 test package is archived and uninstalled; main app 337 / 0.9.170 and saved progress remain intact.

The two-cell geometry discrepancy is closed. Exact later refill/RNG, cascade targeting, sound and human difficulty remain unproven; the native reference includes five event powers that are excluded from our clean opening. This remains a separate preview and does not claim main-app or backend integration. Level 45 awaits owner review; Level 46 has not started.

APK: E:\\HOTR_BuildTemp\\Review458\\GoldenHeart_GameplayReview458C.apk
SHA256: {b['apkSha256']}
'''
(O/'TEST_FINDINGS_AND_NEXT_STEPS.txt').write_text(summary,encoding='utf-8')
save('Findings.json',dict(status='PASS_LEVEL45_GEOMETRY_CORRECTION458',level=45,closed='Two extra upper-right cells anddependent data removed; native83-cell mask matches; original cell pitch restored.',native=n,device=d,remaining=['Exact later RNG/refill,targeting,audio andhuman balance','Main-app/backend integration','Earlier Review426 tutorial gaps'],level46Started=False))
figures=[('../Review457/Reference/BeforeEventPlacement.png','Reference: original83-cell board'),('../Review457/Phone/ManualOpening.png','Before: two extra cells at top right'),('Phone/BuildB_EnlargedOpening.png','Intermediate: correct83 cells but enlarged artwork'),('Phone/ManualOpening.png','Final realme:83 cells with original tile/obstacle size'),('Phone/Final.png','Realme: all objectives completed'),('NativeStage0.png','Native GPU: corrected board footprint'),('Phone/RetryOpening.png','Realme: retry restores the corrected opening')]
for name,_ in figures:assert (O/name).exists(),name
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Level45 board correction / Review458</title><style>body{margin:0;background:#eaf4fd;color:#183049;font:16px/1.6 system-ui}main{max-width:1060px;margin:auto;padding:28px}pre{white-space:pre-wrap;font:inherit}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:20px}figure{margin:0;padding:14px;background:white;border-radius:12px}img{width:100%;height:auto;max-height:800px;object-fit:contain}figcaption{font-weight:600}</style><main><h1>Level45 — upper-right board correction</h1><pre>'''+html.escape(summary)+'</pre><section>'+''.join('<figure><img src="'+html.escape(f)+'"><figcaption>'+html.escape(t)+'</figcaption></figure>' for f,t in figures)+'</section></main></html>'
(O/'Comparison.html').write_text(page,encoding='utf-8')
doc=R/'Codex_Handoff/Documentation/458_LEVEL45_UPPER_RIGHT_BOARD_GEOMETRY_CORRECTION.md';doc.write_text('# Level 45 — upper-right board correction\n\n'+summary+'\nChanged source: '+', '.join('`'+j['path']+'`' for j in read(O/'SourceBaseline/Receipt.json'))+'; exact prior resource/metas, `LevelFortyFive458Verification.cs`/meta and `Verification/Tools/Review458`. No original art or GUID replacement.\n\n[Visual comparison](../../Verification/Evidence/GoldenHeart/Review458/Comparison.html). Evidence also includes `ReferenceMaskMatch.json`, `GeometryDiff.json`, `DefinitionDiff.json`, `SourceCloneParity.json`, native/regression/build and physical-device receipts.\n',encoding='utf-8')
head=f'''18 November review458 LEVEL45 CORRECTION: Removed the two upper-right cells retained by Review 457, including their tile, floor and spawn data. Level 45 now matches the native 8x11, 83-cell mask. The 20 moves, 63 eggs, two seals, 81 floor targets, 14 native colors and approved artwork are unchanged. The generated board, mask, floor, touch bounds and rays follow the corrected dimensions. Previous 85-cell definitions and older saved attempts recover without migration; Level 44 is unchanged. Native: {n['checks']} checks, three GPU stages and 32 passing regression suites. Android: zero errors/warnings. Realme: {d['frames']} audited frames, {d['actions']}-move clear with {n['routeMovesLeft']} left, retry and {d['interceptions']} absorptions; zero audited faults. An OS tap at the removed position changed nothing. Installed hash and fresh manual Level 45 verified; superseded QA457 archived/removed. Main app, profile and backend untouched. Two-cell discrepancy and unintended 12.5% enlargement CLOSED. Exact later RNG/refill, targeting, audio, human balance, main integration and earlier Review 426 tutorial gaps remain open. Level 45 IN_REVIEW; Level 46 not started. See 458_LEVEL45_UPPER_RIGHT_BOARD_GEOMETRY_CORRECTION.md and Verification/Evidence/GoldenHeart/Review458/Comparison.html.\n\n'''
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=R/'Codex_Handoff/Documentation'/name;s=p.read_text(encoding='utf-8-sig')
 if 'review458 LEVEL45 CORRECTION' not in s:s=s[:s.index('\n')+1]+'\n'+head+s[s.index('\n')+1:].lstrip('\n');p.write_text(s,encoding='utf-8')
p=R/'Verification/Evidence/GoldenHeart/Review457/Comparison.html';s=p.read_text(encoding='utf-8');banner='<p><strong>Superseded:</strong> the two extra upper-right cells shown in this report were removed in <a href="../Review458/Comparison.html">Review458 — corrected Level45</a>.</p>'
if 'Review458 — corrected Level45' not in s:p.write_text(s.replace('<main>','<main>'+banner,1),encoding='utf-8')
print('PASS_REVIEW458:two-cell geometry correction,32 regressions andphysical preview verified.')
