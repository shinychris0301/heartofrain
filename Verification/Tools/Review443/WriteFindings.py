from pathlib import Path
import collections
import hashlib
import html
import json
import re
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/GoldenHeart/Review443'
SRC = ROOT / 'Unity/Assets/HeartOfTheRain'
CLONE = Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def save(name, value):
    (OUT / name).write_text(json.dumps(value, indent=2, ensure_ascii=True) + '\n', encoding='utf-8')

native = read(OUT / 'NativeChecks.json')
build = read(OUT / 'BuildB/BuildReceipt.json')
device = read(OUT / 'LDPlayer/DeviceChecks.json')
installed = read(OUT / 'LDPlayer/InstalledReceipt.json')
manual = read(OUT / 'LDPlayer/ManualChecks.json')
assert native['status'] == 'PASS_LEVEL31_NATIVE443' and native['checks'] == 1564
assert build['status'] == 'PASS_ISOLATED_REVIEW443' and build['errors'] == build['warnings'] == 0
assert device['status'] == 'PASS_LEVEL31_DEVICE443' and device['finalWon'] and device['retryPassed']
assert installed['status'] == 'PASS_MANUAL_INSTALL443' and installed['apkSHA256'] == build['apkSha256']
assert manual['actions'] == manual['createdPowers'] == 0 and manual['moves'] == 17 and manual['soil'] == 45
assert all(device[k] == 0 for k in ['errors', 'exceptions', 'hudMismatchFrames', 'boundsViolations', 'terrainMismatchFrames', 'materialFaultFrames', 'textFaultFrames'])
assert sha(SRC / 'M47/Data/Levels/C01_L030.json') == read(OUT / 'Approved30.json')['levelJSONSHA256']

files = [
    'M46/Runtime/BoardModel.cs', 'M46/Runtime/BoardPresentation.cs', 'M46/Runtime/M46AtlasBank.cs',
    'M46/Runtime/SoilPresentation443.cs', 'M47/Runtime/ConnectedSoil443.cs',
    'M47/Runtime/CoveredFloorVisual255.cs', 'M47/Runtime/GameplayScreen.cs',
    'Boosters/Runtime/BoosterRulesPure.cs', 'App/Profile/Runtime/VersionedLevel117.cs',
    'App/PreLevel/Runtime/ObstacleIntroductionRules.cs', 'M47/Data/Levels/C01_L031.json',
    'Resources/HOTR_LegacyLevels443/C01_L031.json',
]
files += [p.relative_to(SRC).as_posix() for p in (SRC / 'Gameplay/Art/Review443').rglob('*') if p.is_file()]
parity = []
for rel in files:
    source, clone = SRC / rel, CLONE / rel
    assert clone.exists(), rel
    a, b = sha(source), sha(clone)
    if a == b:
        parity.append(dict(path=rel, sha256=a, parity='exact bytes'))
    else:
        assert rel.endswith('.meta'), rel
        matched = {}
        for field in ['guid', 'enableMipMap', 'sRGBTexture', 'isReadable', 'filterMode', 'maxTextureSize', 'textureType', 'spriteMode', 'spritePixelsToUnits', 'alphaIsTransparency']:
            pattern = r'^\s*' + field + r': (.*)$'
            x = re.findall(pattern, source.read_text(), re.M)
            y = re.findall(pattern, clone.read_text(), re.M)
            assert x == y, (rel, field, x, y)
            if x:
                matched[field] = x
        assert 'guid' in matched
        parity.append(dict(path=rel, sourceSHA256=a, cloneSHA256=b, parity='same GUID and critical import settings; engine-generated sprite metadata differs', matched=matched))
save('SourceCloneParity.json', dict(status='PASS_SOURCE_CLONE_PARITY443', files=parity))

level = read(SRC / 'M47/Data/Levels/C01_L031.json')
prior = read(SRC / 'Resources/HOTR_LegacyLevels443/C01_L031.json')
fields = sorted(k for k in level.keys() | prior.keys() if level.get(k) != prior.get(k))
assert fields == sorted(['revision', 'integrationNotes', 'initialPowerUps', 'initialTiles', 'soilClearVersion443'])
assert len(level['initialTiles']) == len(level['activeCells']) == 69 and not level['initialPowerUps']
assert len(prior['initialPowerUps']) == 5
save('DataDiff.json', dict(status='PASS_LEVEL31_DATA_DIFF443', changedFields=fields,
    priorSHA256=sha(SRC / 'Resources/HOTR_LegacyLevels443/C01_L031.json'),
    currentSHA256=sha(SRC / 'M47/Data/Levels/C01_L031.json'),
    openingOrdinaryTiles=dict(prior=len(prior['initialTiles']), current=69), removedUnearnedPowers=5,
    soilClearVersion443=1, geometry='unchanged: 9 columns x 9 rows, 69 active cells',
    goals=level['goals'], tileSeed=level['tileSeed'], savedAttemptPredecessorRetained=True))

rows = [[None, None, 2, 4, 5, 4, 2, None, None], [None, 2, 4, 1, 5, 1, 4, 2, None],
    [2, 4, 1, 2, 1, 2, 1, 4, 2], [4, 1, 2, 1, 4, 1, 2, 1, 4], [5, 5, 4, 5, 2, 5, 4, 5, 5],
    [4, 1, 2, 1, 5, 1, 2, 1, 4], [2, 4, 1, 2, 4, 2, 1, 4, 2], [None, 2, 4, 1, 5, 1, 4, 2, None],
    [None, None, 2, 4, 5, 4, 2, None, None]]
mapping = {(p['x'], p['y']): p['color'] for p in level['initialTiles']}
for row, y in zip(rows, range(8, -1, -1)):
    for x, color in enumerate(row):
        assert mapping.get((x, y)) == color, (x, y, color)
save('Reference/Observations.json', dict(status='REVIEWED_REFERENCE31',
    manifest='Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L031.json',
    cleanOpening='BeforeIntro.png', encodedVideoPositionSeconds=24.15,
    video='Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0be74dd5-3570-407a-b938-f3c46382b1ff/Video/MV237_20261109T212943_101136100_0001.mp4',
    geometry=dict(columns=9, rows=9, active=69, rowWidthsTopToBottom=[5, 7, 9, 9, 9, 9, 9, 7, 5]),
    moves=17, soil=45, openingColorsTopToBottom=rows, colorIDs=dict(Leaf=1, Heart=2, Sun=4, WaterDrop=5),
    terrain='Under tiles; not a blocking body. Matching on soil and direct power contacts clear the contacted cells.',
    guide='A simple introductory card, not a forced swap. Localized text retained; seven-second display.',
    referenceBonusPowers=5, referenceClear=dict(actions=3, movesLeft=14, eventAided=True),
    localClear=dict(actions=7, movesLeft=10, startingPowers=0),
    limits=['Reference clear used event-granted powers and is not an unaided difficulty comparison.', 'Exact Android animation timing, later native RNG/refill, and human difficulty are not established.']))

art = []
for p in sorted((SRC / 'Gameplay/Art/Review443').rglob('*.png')):
    with Image.open(p) as im:
        alpha = im.getchannel('A').getextrema() if 'A' in im.getbands() else None
        art.append(dict(path=p.relative_to(ROOT).as_posix(), sha256=sha(p), size=list(im.size), mode=im.mode, alphaRange=alpha))
save('ArtValidation.json', dict(status='PASS_ART_METADATA443', mode='built-in image_gen', images=art,
    importSizes=dict(surface=512, icon=256), presentation='One texture mapping across the board; no mirrored per-cell motif. External contour only; natural brown material.'))

regressions = []
for p in sorted((OUT / 'Regressions').rglob('*.json')):
    r = read(p)
    if isinstance(r, dict) and 'status' in r:
        assert r['status'].startswith('PASS_') and not r.get('error'), p
        regressions.append(dict(file=p.relative_to(OUT).as_posix(), status=r['status'], checks=r.get('checks')))
assert len(regressions) == 9
limits = [
    'Physical-device testing is pending: only the dedicated LDPlayer emulator was connected.',
    'The first ordinary swipe and outside-mask tap were Android OS inputs. The remaining six clear actions used normal-speed GameplayScreen handlers; this is not a wholly manual or human balance test.',
    'Reference playback had five event bonus powers; local opening has none. Exact native refill/RNG and later cascade parity remain unverified.',
    'This separate Level31 preview does not certify the main app pre-level modal, profile settlement, celebration, ads, payments, or hosted catalog. Earlier Review426 tutorial gaps remain open.',
]
save('Findings.json', dict(status='PASS_LEVEL31_REVIEW443B_READY_FOR_OWNER', date='2026-11-18', level=31, ownerApprovedThrough=30,
    rootCauses=['Per-cell soil art exposed repeated edges and a mirrored texture motif.', 'The prior preview was too orange and visually flat.', 'Soil contact events were delayed until the end of the power sequence; direct tools did not clear this terrain.'],
    changes=['New original brown soil surface and separate soil icon.', 'Connected 45-cell terrain with contours only at exposed boundaries.', 'Contact-timed clearing, moving downward crumbs, synchronized goal counter.', 'All 69 verified opening colors and no unearned event powers.', 'Legacy JSON/checkpoint recovery retained.'],
    native=native, device=device, installed=installed, build=build, regressions=regressions,
    art=dict(mode='built-in image_gen', assets='Unity/Assets/HeartOfTheRain/Gameplay/Art/Review443/Resources/HOTR_Soil443', prompts='ArtPrompts.json'),
    fullClear=dict(actions=7, movesLeft=10, soil=45), mainInstalledAppTouched=False, hostedCatalogDeployed=False, level32Started=False,
    apk='E:/HOTR_BuildTemp/Review443/GoldenHeart_GameplayReview443B.apk', limitations=limits))

figures = [('Reference: clean opening before bonus powers', 'Reference/BeforeIntro.png'),
    ('Rebuilt soil: installed LDPlayer opening', 'LDPlayer/OpeningSoil.png'), ('Localized soil introduction', 'LDPlayer/SoilIntroduction.png'),
    ('First normal match: 43 soil / 16 moves', 'LDPlayer/AfterAndroidFirst.png'),
    ('Falling soil crumbs', 'LDPlayer/MovingSoilCrumbs.png'), ('Full clear', 'LDPlayer/Final.png'),
    ('Retry restores the complete opening', 'LDPlayer/RetryOpening.png'), ('Fresh manual preview', 'LDPlayer/ManualOpening.png')]
cards = ''.join('<figure><figcaption>'+html.escape(title)+'</figcaption><a href="'+path+'"><img loading="lazy" src="'+path+'"></a></figure>' for title, path in figures)
links = [('Findings.json', 'Full findings'), ('NativeChecks.json', 'Native checks'), ('LDPlayer/DeviceChecks.json', 'LDPlayer audit'),
    ('LDPlayer/InstalledReceipt.json', 'Installed APK'), ('SourceCloneParity.json', 'Source/clone parity'), ('DataDiff.json', 'Level diff'),
    ('Reference/Observations.json', 'Reference mapping'), ('ArtPrompts.json', 'Exact art prompts'), ('ArtValidation.json', 'Art validation')]
page = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level31 soil redesign - Review443 B</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98;margin-right:14px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page += '<h1>Level31: connected soil redesign</h1><p class="note">New natural-brown soil replaces the flat, orange, repeated-cell preview. The connected terrain aligns to the 45 target cells; external contours, contact-timed clearing and downward crumbs make each change readable. Level30 is approved; this Level31 B preview is ready for owner review.</p>'
page += '<p>Preserved reference 9x9 mask / 69 active cells, 17 moves and 45 soil. All 69 opening colors were mapped before the reference bonus powers arrived. The local opening has zero bonus powers. First normal match: 45 to 43 soil. Checked full clear: 7 actions / 10 moves left, then retry.</p>'
page += f'<p>Native Unity2022: {native["checks"]} assertions / {native["gpuSamples"]} GPU renders. Installed LDPlayer: {device["frames"]} audited frames, {device["crumbFrames"]} frames with moving crumbs; zero audited runtime, text, material, bounds, terrain or HUD faults. Android build: zero errors/warnings. Nine targeted regressions passed, including approved Level30 and legacy saved definitions.</p>'
page += '<p>'+''.join('<a href="'+path+'">'+html.escape(title)+'</a>' for path,title in links)+'</p><section>'+cards+'</section>'
page += '<h2>Installed LDPlayer gameplay capture</h2><video controls preload="metadata" src="LDPlayer/SoilGameplay.mp4" poster="LDPlayer/OpeningSoil.png"></video>'
page += '<h2>Scope and remaining limits</h2><ul>'+''.join('<li>'+html.escape(s)+'</li>' for s in limits)+'</ul><p>Separate package: com.heartoftherain.review443. The fresh manual preview has no automatic play or timeout. Superseded emulator QA30 was archived and removed. Main app/profile and hosted catalog were untouched. Level32 has not been started.</p></html>'
(OUT / 'Comparison.html').write_text(page, encoding='utf-8')

doc = ROOT / 'Codex_Handoff/Documentation/443_LEVEL31_SOIL_REFERENCE_AND_DESIGN_REVIEW.md'
doc.write_text('''# Level31 soil reference and design review

18 November 2026. Owner approved Level30 Review442 D, then requested a redesign because the Level31 obstacle differed from the reference and did not align. Status: **IN_REVIEW on LDPlayer**, final B. No physical phone was connected. Stop at Level31 pending owner review.

The reference is a 9-column, 9-row mask with 69 active cells (top-to-bottom widths 5/7/9/9/9/9/9/7/5), 17 moves, and 45 soil cells under the tiles. It is terrain, not a blocking body. Decoded the clean pre-introduction frame at encoded 24.15 seconds and mapped all 69 ordinary colors. Retained the mask, seed58331, moves and target; removed five copied event-granted powers. Only Leaf1, Heart2, Sun4 and Drop5 are regular tiles. Reference's aided three-action clear is not an unaided difficulty comparison.

Root causes were per-cell art with visible repetition, an overly orange/flat first preview, delayed soil updates at the end of power sequences, and missing direct-tool terrain clearing. New original R2 surface and icon use built-in image_gen; exact prompts and paths are recorded. The connected mesh draws only external contours and maps the texture once over the board. The material shifts the rendered surface toward natural brown. The objective and introduction show the new icon. Old artwork/GUIDs remain for historical and later unreviewed definitions.

New Level31 uses soilClearVersion443=1. Ordinary matches, powers and Hammer/Axe/Ram contacts clear soil at their actual model contact times. Atlas leaves the terrain unchanged. Four spinning, downward-moving crumbs per cleared cell last 0.8 seconds and fade after 0.52 seconds. Effects do not award rewards. The existing localized introduction is readable for seven seconds; the reference has an intro card, not a forced swipe. Other levels remain on existing rules. Exact prior Level31 JSON/config/checkpoints, including its five powers, remain recoverable through HOTR_LegacyLevels443. The existing earlier343 version remains supported.

Native Unity2022.3.62f3: 1,564 assertions / four GPU samples passed. Verified all opening colors, 45 connected targets, first match 43 remaining, tool stock/move accounting, contact timing, finite moving crumbs, cleared holes, no internal seams, HUD ordering, both playback compilers, full clear, and exact checkpoint parity against an untimed control with the same opening. Checked clear: seven actions / ten moves left, 45 unique clear events and 12 normally-created powers. Regressions passed: Level30 2932, Level29 2021, Level28 3103, Level24 2494, Level22 1588, Ram model1063, Ram tutorial1235, SavedDefinitions795, Introduction755. Approved Level30 JSON hash is unchanged.

Final B Android build uses the established qualified Unity6 clone with zero errors/warnings. Runtime/data/PNG source and clone bytes match; Unity-generated metadata differences retain the same GUIDs and critical import settings. Build guards/settings restore by exact hash. Workspaces, logs, caches and APK are on E:.

LDPlayer (dedicated emulator-5560): 4,238 audited frames, 650 crumb frames, actual Android outside-mask rejection and first normal swipe, remaining six actions through normal-speed GameplayScreen handlers, full clear and retry. Zero runtime/errors/exceptions, text, terrain, material, bounds or HUD faults. Verified installed final hash. Left a fresh manual Level31 with 17 moves, 45 soil, zero powers/accepted actions and tool stock3; no automatic play or timeout. Superseded emulator QA442 report archived before exact package uninstall. Main installed app/profile and hosted catalog were untouched.

Limits: no physical-device test; not wholly manual or human difficulty certification. Reference later RNG/refill/cascade parity remains unverified. Main-app pre-level modal, settlement, celebration, ads, payments and hosted deployment are outside this isolated preview. Earlier Review426 tutorial gaps remain open. Level32 not started.

Changed source: Level31 JSON; BoardModel; BoosterRulesPure; BoardPresentation/M46AtlasBank/new SoilPresentation443; GameplayScreen/CoveredFloorVisual255/new ConnectedSoil443 and shader; ObstacleIntroductionRules; VersionedLevel117; verification fixtures; new R2 soil art/meta and exact legacy JSON/meta. Tools: Verification/Tools/Review443.

APK: E:/HOTR_BuildTemp/Review443/GoldenHeart_GameplayReview443B.apk. Package: com.heartoftherain.review443. SHA-256: 87dafc4a4809b8edebf73e946d4911be5933cca6517547f8255d3cbff1955b8d.

Evidence: Verification/Evidence/GoldenHeart/Review443/Comparison.html, Findings.json, NativeChecks.json, LDPlayer/DeviceChecks.json, LDPlayer/InstalledReceipt.json, SourceCloneParity.json, DataDiff.json, ArtPrompts.json, ArtValidation.json and Reference/Observations.json.
''', encoding='utf-8')

update = '18 November review443 LEVEL31: Owner approved30 Review442 D. Reviewed clean native9x9/69-cell opening,17 moves/45 soil; all69 colors mapped and5 unearned event powers removed. New original brown R2 soil surface/icon, connected external contours, no per-cell mirrored motif. Contact-timed match/power/direct-tool clears and falling crumbs are scoped by soilClearVersion443=1; exact prior JSON/checkpoints retained. Native1564/4 GPU; nine targeted regressions pass, approved30 JSON unchanged. Final B Android errors0/warnings0. LDPlayer4238 frames,650 crumb frames, actual OS outside rejection/first swipe, checked-handler clear7/10 left and retry; zero audited runtime/render/text/HUD faults. Final installed hash/manual opening verified; QA442 archived/removed on emulator. Main app/profile/catalog untouched. No physical phone connected; exact native refill/human balance/main-app integration and Review426 tutorial gaps remain open. Level31 IN_REVIEW;32 not started. See443_LEVEL31_SOIL_REFERENCE_AND_DESIGN_REVIEW.md and Verification/Evidence/GoldenHeart/Review443/Comparison.html.'
for name in ['00_START_HERE.md', '01_STATUS_AND_DECISIONS.md']:
    path = ROOT / 'Codex_Handoff/Documentation' / name
    text = path.read_text(encoding='utf-8-sig')
    if update not in text:
        first, rest = text.split('\n', 1)
        path.write_text(first + '\n\n' + update + '\n' + rest, encoding='utf-8')
prior_doc = ROOT / 'Codex_Handoff/Documentation/442_LEVEL30_GUARDIAN_SEAL_AND_RED_IMPACT_REVIEW.md'
text = prior_doc.read_text(encoding='utf-8-sig')
approval = '18 November 2026 follow-up: owner approved final Level30 Review442 D and authorized Level31. The frozen Level30 definition hash is recorded in Review443/Approved30.json; Level31 work leaves it unchanged.'
if approval not in text:
    prior_doc.write_text(text.rstrip() + '\n\n' + approval + '\n', encoding='utf-8')
print('PASS: Level31 B findings, source parity, reference map, art validation and current documentation written.')
