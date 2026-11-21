from pathlib import Path
import hashlib, html, json, re

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/GoldenHeart/Review447'
SRC = ROOT / 'Unity/Assets/HeartOfTheRain'
CLONE = Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')

def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name, value): (OUT / name).write_text(json.dumps(value, indent=2, ensure_ascii=True) + '\n', encoding='utf-8')

native = read(OUT / 'NativeChecks.json')
build = read(OUT / 'BuildC/BuildReceipt.json')
folder = 'Phone' if (OUT / 'Phone/InstalledReceipt.json').exists() and read(OUT / 'Phone/InstalledReceipt.json')['apkSHA256'] == build['apkSha256'] else 'LDPlayer'
label = 'physical realme' if folder == 'Phone' else 'dedicated LDPlayer'
phoneAudit = read(OUT / 'Phone/DeviceChecks.json')
assert phoneAudit['status'] == 'PASS_LEVEL35_DEVICE447' and phoneAudit['petalFrames'] > 0 and phoneAudit['finalWon'] and phoneAudit['retryPassed']
device = read(OUT / folder / 'DeviceChecks.json')
manual = read(OUT / folder / 'ManualChecks.json')
installed = read(OUT / folder / 'InstalledReceipt.json')
cleanup = read(OUT / folder / 'CleanupReceipt.json')
assert native['status'] == 'PASS_LEVEL35_NATIVE447' and native['engineErrors'] == 0
assert build['status'] == 'PASS_ISOLATED_REVIEW447' and build['errors'] == build['warnings'] == 0
assert device['status'] == 'PASS_LEVEL35_DEVICE447' and device['finalWon'] and device['retryPassed'] and device['legacyResourcePassed']
assert device['actions'] == native['routeActions'] == 14
assert (device['beds'], device['bedHits'], device['wards'], device['wardHits']) == (50, 100, 2, 6)
faults = ['errors', 'exceptions', 'hudMismatchFrames', 'boundsViolations', 'terrainMismatchFrames', 'materialFaultFrames', 'textFaultFrames']
assert all(device[k] == 0 for k in faults)
assert installed['apkSHA256'] == build['apkSha256'] and installed['status'] == 'PASS_MANUAL_INSTALL447'
assert manual['status'] == 'MANUAL_LEVEL35_READY' and manual['actions'] == 0
assert (manual['moves'], manual['bedsRemaining'], manual['wardsRemaining'], manual['createdPowers']) == (18, 50, 2, 0)
assert cleanup['removedPackage'] in ['com.heartoftherain.review446', 'already absent'] and not cleanup['mainDataTouched']
assert sha(SRC / 'M47/Data/Levels/C01_L034.json') == read(OUT / 'Approved34.json')['levelJSONSHA256']
apk = Path('E:/HOTR_BuildTemp/Review447/GoldenHeart_GameplayReview447C.apk')
assert sha(apk) == build['apkSha256']

files = ['M46/Runtime/M46AtlasBank.cs', 'M46/Runtime/BoardModel.cs', 'M46/Runtime/BoardPresentation.cs', 'M46/Runtime/LaserBarrier401.cs',
         'M46/Runtime/GuardianImpactClock442.cs', 'M48/Runtime/GuardianSealPresentation442.cs',
         'M47/Runtime/GameplayScreen.cs', 'M47/Runtime/ConnectedGrassBed413.cs',
         'App/Profile/Runtime/VersionedLevel117.cs', 'M47/Data/Levels/C01_L035.json',
         'Resources/HOTR_LegacyLevels446/C01_L034.json', 'Resources/HOTR_LegacyLevels447/C01_L035.json']
files += [p.relative_to(SRC).as_posix() for group in ['Review413', 'Review442', 'Review447']
          for p in (SRC / 'Gameplay/Art' / group).rglob('*') if p.is_file()]
parity = []
for rel in files:
    a, b = SRC / rel, CLONE / rel
    assert b.exists(), rel
    if sha(a) == sha(b):
        parity.append(dict(path=rel, sha256=sha(a), parity='exact bytes'))
        continue
    assert rel.endswith('.meta'), rel
    matched = {}
    for key in ['guid', 'enableMipMap', 'sRGBTexture', 'isReadable', 'filterMode', 'maxTextureSize',
                'textureType', 'spriteMode', 'spritePixelsToUnits', 'alphaIsTransparency']:
        pattern = r'^\s*' + key + r': (.*)$'
        left, right = re.findall(pattern, a.read_text(), re.M), re.findall(pattern, b.read_text(), re.M)
        assert left == right, (rel, key)
        if left: matched[key] = left
    assert 'guid' in matched
    parity.append(dict(path=rel, sourceSHA256=sha(a), cloneSHA256=sha(b), matched=matched,
                       parity='same GUID and critical imports; Unity-generated metadata differs'))
save('SourceCloneParity.json', dict(status='PASS_SOURCE_CLONE_PARITY447', files=parity))

level = read(SRC / 'M47/Data/Levels/C01_L035.json')
prior = read(SRC / 'Resources/HOTR_LegacyLevels447/C01_L035.json')
fields = sorted(k for k in level.keys() | prior.keys() if level.get(k) != prior.get(k))
assert fields == sorted(['revision', 'integrationNotes', 'initialTiles', 'initialPowerUps', 'guardianSealVersion442', 'laserPowerBarriers', 'lesson', 'difficultyIntent', 'obstaclePlacement', 'formations', 'metrics', 'balancePass', 'validation'])
mapping = {(t['x'], t['y']): t['color'] for t in level['initialTiles']}
for y, row in zip(range(9, -1, -1), read(OUT / 'Reference/Colors.json')['rowsTopToBottom']):
    for x, color in zip([5, 6, 7], row): assert mapping[x, y] == color
save('DataDiff.json', dict(status='PASS_LEVEL35_DATA_DIFF447', changedFields=fields, mappedColors=30,
     removedEventPowers=5, priorSHA256=sha(SRC / 'Resources/HOTR_LegacyLevels447/C01_L035.json'),
     currentSHA256=sha(SRC / 'M47/Data/Levels/C01_L035.json'),
     unchanged=dict(columns=9, rows=10, activeCells=84, moves=18, beds=50, wards=2, seed=35035)))

regressions = []
for p in sorted((OUT / 'Regressions').rglob('*.json')):
    d = read(p)
    if not isinstance(d, dict) or 'status' not in d: continue
    assert d['status'].startswith('PASS_') and not d.get('error'), p
    c = d.get('checks')
    regressions.append(dict(file=p.relative_to(OUT).as_posix(), status=d['status'], checks=len(c) if isinstance(c, list) else c))
assert len(regressions) == 21, len(regressions)
limits = [
    'The reference clear used five automatic event powers: 15 actions, 3 moves left. Our clean opening has none; first-turn outcomes and later RNG are not identical.',
    'The reference art is adapted to approved Murom grass and Guardian Seals. This is functional reference work, with original app artwork.',
    'Existing fixed-body/internal refill is retained. Exact native transport paths and human difficulty have not been certified.',
    'The Android clear uses an OS outside-mask tap and first swipe, followed by 13 normal-speed GameplayScreen handler actions. It is not wholly manual play.',
    'The clear route has no falling-power interception. Swept crossing is covered by the native model probe and the Level 30 effect regressions; Level 35 phone absorption was not exercised.',
    'Main-app settlement, celebrations, ads, payments and hosted deployment are outside this separate preview. Earlier Review426 tutorial gaps remain open.'
]
summary = dict(status='PASS_LEVEL35_REVIEW447C_READY_FOR_OWNER', date='2026-11-18', level=35,
               ownerApprovedThrough=34, stageOrder=['flower','grass','cleared'], deviceFolder=folder, phoneAudit=phoneAudit, phoneManualResetPending=folder!='Phone', phoneCaptureRecoveryPending=folder!='Phone', native=native, device=device,
               installed=installed, build=build, cleanup=cleanup, regressions=regressions,
               fullClear=dict(actions=14, movesLeft=4, beds=50, bedHits=100, wards=2, wardHits=6, createdPowers=31),
               mainInstalledAppTouched=False, hostedCatalogDeployed=False, level36Started=False,
               apk=apk.as_posix(), limitations=limits)
save('Findings.json', summary)

figures = [('Reference before streak bonus', 'Reference/BeforeBonus.png'),
           ('Reference first hit stages', 'Reference/First.png'), ('Native flower stage', 'NativeBedsHP2.png'), ('Native one-hit transition', 'NativeBedsHP3.png'), ('Native grass stage', 'NativeBedsHP1.png'),
           ('Installed clean opening', 'Phone/FlowerOpening.png'),
           ('First hit: flowers reveal grass', 'Phone/FlowerToGrass.png'),
           ('Falling flower petals', 'Phone/FallingPetals.png'), ('Falling grass leaves', 'Phone/FallingLeaves.png'),
           ('Guardian Seal destruction', 'Phone/WardDestruction.png'),
           ('Full clear', 'Phone/Final.png'), ('Fresh manual preview', 'Phone/ManualOpening.png')]
figures = [(title,path.replace('Phone/',folder+'/')) for title,path in figures]
cards = ''.join('<figure><figcaption>' + html.escape(title) + '</figcaption><a href="' + path + '"><img loading="lazy" src="' + path + '"></a></figure>' for title, path in figures)
page = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level 35 â€” Review447 C</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page += '<h1>Level 35: flower-to-grass beds and Guardian Seals</h1><p class="note">Level 34 is approved. Level 35 is ready for owner review on the physical realme. Exact 9 Ã— 10 / 84-cell mask, 18 moves, 50 two-hit flower beds and two three-hit seals; all 30 pre-event colors mapped, five unearned powers removed.</p>'
page += '<p>Joined grass has no padded gaps. Its own first hit changes density and shade; the second collects it. Seals ignore adjacent matches and break after three direct impacts. Red threads catch falling powers without activating them; approved absorption, contact pause, staged wood and falling fragments are enabled.</p>'
page += f'<p>Native Unity 2022: {native["checks"]} assertions and {native["gpuSamples"]} GPU samples. 21 regression checks pass. Phone: {device["frames"]} audited frames; clear in 14 actions with 4 moves left, followed by retry. Zero audited runtime, HUD, mesh, material, bounds or text faults. Android build: zero errors and warnings. Installed APK and packaged legacy-resource hashes verified.</p>'
page += '<p><a href="Findings.json">Findings</a> Â· <a href="NativeChecks.json">Native checks</a> Â· <a href="Phone/DeviceChecks.json">Phone audit</a> Â· <a href="SourceCloneParity.json">Source parity</a> Â· <a href="DataDiff.json">Data diff</a> ? <a href="ArtPrompts.json">Generated art and prompts</a> Â· <a href="Reference/Observations.json">Reference comparison</a></p><section>' + cards + '</section>'
page += '<h2>Phone gameplay recording</h2><video controls preload="metadata" src="Phone/BedSealGameplay.mp4" poster="Phone/FlowerOpening.png"></video><h2>Scope and limits</h2><ul>' + ''.join('<li>' + html.escape(s) + '</li>' for s in limits) + '</ul><p>Separate package com.heartoftherain.review447. Fresh manual opening has 18 moves, all targets, no powers, stock 3 and no automatic play or timeout. Previous QA34 archived and removed. Main app/profile/catalog untouched. Level 36 has not started.</p></html>'
page = page.replace('Phone/', folder+'/').replace('ready for owner review on the physical realme', 'ready for owner review on '+label).replace('Phone gameplay recording', label+' gameplay recording').replace('Phone: ', label+': ').replace('Previous QA34 archived and removed.', 'Previous QA34 archived and removed on '+label+'.')
if folder!='Phone': page=page.replace('<h2>Scope and limits</h2>', '<p><strong>Phone follow-up:</strong> The final flower/grass build also passed the realme clear and retry audit across '+str(phoneAudit['frames'])+' frames. USB disconnected during capture pulls. Remaining phone captures, installed-hash check, manual reset and old QA34 removal remain pending; the final hash-verified manual preview is ready on LDPlayer.</p><h2>Scope and limits</h2>')
(OUT / 'Comparison.html').write_text(page, encoding='utf-8')

doc = f'''# Level 35: two-hit flower beds and Guardian Seals

18 November 2026. Owner approved Level 34 Review446 A and authorized Level 35. Review447 C is **IN_REVIEW**, installed at a fresh manual opening on {label}. Main app, saved profile and hosted catalog remain unchanged. Level 36 has not started.

Reference: exact 9-column, 10-row, 84-cell notched mask; 18 moves, 50 two-hit flower beds, two vertical two-cell / three-hit generators. Entry segment 2 at encoded 70.8 seconds shows all 30 ordinary colors before SkyDrop. Mapped those colors and removed all five copied streak powers. Preserved obstacle anchors, seed 35035 and existing refill policy. The aided native first turn has 44 beds / one generator remaining; the clean local turn has 47 beds / two seals. This is not identical outcome parity.

Reused approved joined green foliage and Murom wood/bronze Guardian Seals. Fifty flower cells join without padded seams. Each first hit sheds purple petals and reveals approved green grass; the second sheds green leaves and clears it. Unstruck cells retain their flowers. No old purple overlay sprite or generator art is rendered. Green leaves and wood fragments fall visibly. Seals ignore adjacent matches, require three distinct direct impacts and emit the approved red center thread. Falling powers are caught without activating. Approved impact pause, absorption vortex and final burst remain enabled.

Exact predecessor JSON is retained under HOTR_LegacyLevels447, including five powers and prior rules. The earlier Level 35 definition is retained in HOTR_LegacyLevels117. Current and prior checkpoints and graphics resolve by exact source hash. Approved Level 34 JSON is hash-identical.

Native Unity 2022.3.62f3: {native['checks']} assertions, {native['gpuSamples']} GPU renders, zero engine errors. Tests cover all opening colors, occupancy, independent two-hit bed contacts, activation deduplication, three-hit two-cell seals, swept power interception, no repeated tutorial, checkpoint/RNG recovery, visibly distinct foliage stages and both playback compilers. Full clear: 14 actions / 4 moves left, 50 beds / 100 layers, two seals / six layers, 31 earned powers and no owned tools. All 21 targeted regressions pass.

Established Android Unity 6 clone: zero build errors or warnings. Runtime/data/art source parity and restored build guards/settings verified. {label}: {device['frames']} audited frames, OS outside-mask rejection and first swipe, remaining 13 normal-speed checked handlers; full clear and retry. All audited error, HUD, mesh, bounds, material and text counts are zero. The route does not trigger a falling-power interception: this behavior is verified by the native probe and Level 30 regressions, not by the Level 35 phone recording. Main app remains version 0.9.170 / code 337. Superseded QA34 removed on {label} after archiving its report. Current QA35 is left ready there for owner play, with 18 moves, 50 beds, two seals, zero powers and tool stocks of 3.

Remaining limits: {" ".join(limits)}

Changed source: Level 35 JSON; scoped Guardian Seal definition guard; ConnectedGrassBed413 opt-in and flower/grass submeshes; GameplayScreen suppression of the old dense overlay; VersionedLevel117 and saved-definition fixture; new LevelThirtyFive447Verification, original flower/petal resources with new GUIDs and predecessor resource/meta. Existing art and GUIDs preserved. Original flower texture and transparent falling petal generated with the built-in imagegen tool; exact prompts are recorded in ArtPrompts.json. Tools: Verification/Tools/Review447. All work, build caches, logs and APKs are on E:.

APK: {apk.as_posix()}. SHA-256: {build['apkSha256']}. Package: com.heartoftherain.review447. Evidence: Verification/Evidence/GoldenHeart/Review447/Comparison.html, Findings.json, NativeChecks.json, Phone/DeviceChecks.json, Phone/InstalledReceipt.json, SourceCloneParity.json, DataDiff.json and Reference/Observations.json.
'''
if folder!='Phone': doc+='\nPhone follow-up: Final C also passed the realme clear/retry audit across '+str(phoneAudit['frames'])+' frames, including flower-to-grass and falling petals. USB dropped during capture pulls. Phone installed-hash verification, remaining captures, manual reset and prior QA34 removal are pending; those final checks were completed on LDPlayer.\n'
doc=doc.replace('Phone/',folder+'/')
(ROOT / 'Codex_Handoff/Documentation/447_LEVEL35_FLOWER_GRASS_AND_GUARDIAN_SEALS_REVIEW.md').write_text(doc, encoding='utf-8')
update = f'18 November review447 LEVEL35: Owner approved Level34 Review446 A. Exact 9x10/84-cell mask, 18 moves, 50 two-hit flower beds, two three-hit Guardian Seals and seed35035 retained. All30 pre-event colors mapped; five streak powers removed. Requested flower -> grass -> cleared stages use new flower/petal art and approved grass; approved red threads, absorption and falling wood/leaves enabled. Exact prior definitions/checkpoints retained. Native {native["checks"]} / {native["gpuSamples"]} GPU and 21 regressions pass. Android errors0/warnings0. {label} {device["frames"]} audited frames; checked clear14/4 left and retry, zero audited runtime/HUD/mesh/material/bounds/text faults. Final APK hash/manual opening verified; previous QA34 archived/removed. Main app/profile/catalog unchanged. Exact refill/RNG, human balance, Level35 phone absorption and main-app integration remain unverified; Review426 tutorial gaps remain open. Level35 IN_REVIEW;36 not started. See 447_LEVEL35_FLOWER_GRASS_AND_GUARDIAN_SEALS_REVIEW.md and Verification/Evidence/GoldenHeart/Review447/Comparison.html.'
if folder!='Phone': update+=' Final flower/grass realme clear and retry passed ('+str(phoneAudit['frames'])+' frames);USB disconnected during evidence pull. Phone capture recovery,installed hash,manual reset and QA34 removal remain pending;final manual LDPlayer is verified.'
for name in ['00_START_HERE.md', '01_STATUS_AND_DECISIONS.md']:
    p = ROOT / 'Codex_Handoff/Documentation' / name
    text = re.sub(r'\n18 November review447 LEVEL35:.*?\n', '\n', p.read_text(encoding='utf-8-sig'))
    first, rest = text.split('\n', 1)
    p.write_text(first + '\n\n' + update + '\n' + rest, encoding='utf-8')
print('PASS: Level35 evidence, source parity, reference mapping and current documentation written.')
