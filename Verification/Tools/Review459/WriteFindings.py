from pathlib import Path
import hashlib, html, json

root = Path(__file__).resolve().parents[3]
out = root/'Verification/Evidence/GoldenHeart/Review459'
src = root/'Unity/Assets/HeartOfTheRain'
clone = Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def save(name, value):
    (out/name).write_text(json.dumps(value, indent=2) + '\n', encoding='utf-8')

native = read(out/'NativeChecks.json')
build = read(out/'BuildA/BuildReceipt.json')
device = read(out/'Phone/DeviceChecks.json')
manual = read(out/'Phone/ManualChecks.json')
installed = read(out/'Phone/InstalledReceipt.json')
cleanup = read(out/'Phone/CleanupReceipt.json')
apk = Path('E:/HOTR_BuildTemp/Review459/GoldenHeart_GameplayReview459A.apk')
assert native['status']=='PASS_LEVEL46_NATIVE459' and native['engineErrors']==0 and native['gpuSamples']==3
assert build['status']=='PASS_ISOLATED_REVIEW459' and build['errors']==0 and build['warnings']==0
assert sha(apk)==build['apkSha256']==installed['apkSHA256']
assert device['status']=='PASS_LEVEL46_DEVICE459'
assert all(device[key] for key in ['outsideBlockedPassed','finalWon','retryPassed','legacyResourcePassed'])
assert all(device[key]==0 for key in ['errors','exceptions','hudMismatchFrames','boundsViolations','materialFaultFrames','textFaultFrames','introFrames'])
assert all(device[key]>0 for key in ['rodFrames','baseFrames','shardFrames','lateShardFrames','closedFrames','openFrames','lightFrames','flightFrames'])
assert (device['actions'],device['lights'],device['pillars'],device['sections'],device['opened'],device['retired'])==(native['routeActions'],36,2,20,9,9)
assert manual['status']=='MANUAL_LEVEL46_READY' and (manual['actions'],manual['moves'],manual['lightsRemaining'],manual['pillarsRemaining'])==(0,24,36,2)
assert cleanup['mainPackageUnchanged'] and cleanup['retainedCurrent']=='com.heartoftherain.review459'

baseline=read(out/'Baseline.json')
archive=src/'Resources/HOTR_LegacyLevels459/C01_L046.json'
current=src/'M47/Data/Levels/C01_L046.json'
before,after=read(archive),read(current)
assert sha(archive)==baseline['level46SHA256']
assert all(sha(src/f'M47/Data/Levels/C01_L{number}.json')==expected for number,expected in baseline['otherLevels'].items())
assert all(before[key]==after[key] for key in ['columns','rows','activeCells','spawnPoints','movesProposal','goals','obstacles','tileSeed'])
assert len(after['initialTiles'])==34 and not after['initialPowerUps']
paths=['M47/Data/Levels/C01_L046.json','Resources/HOTR_LegacyLevels459/C01_L046.json',
       'M46/Runtime/BoardModel.cs','M47/Runtime/EmeraldColumnVisual417.cs','App/Profile/Runtime/VersionedLevel117.cs']
assert all(sha(src/f)==sha(clone/f) for f in paths)
save('SourceAndBuildParity.json',dict(files={f:sha(src/f) for f in paths},unchangedLevelDefinitions=49))
regressions={}
for name in ['SavedDefinitions','Level45','Level44','Level37']:
    path = out/'Regressions'/name/('VersionedLevels117.json' if name=='SavedDefinitions' else 'NativeChecks.json')
    report = read(path)
    assert report['status'].startswith('PASS_') and not report['error']
    regressions[name]=report['status']
save('Findings.json', dict(level=46,status='READY_FOR_REVIEW',native=native,device=device,regressions=regressions,apkSHA256=sha(apk)))

summary = f"""The Level 46 preview uses the local 90-cell Lantern Vault layout. It has 24 moves, nine four-light cabinets and two ten-section emerald pillars. Five preset Seekers were replaced with ordinary tiles using a locally authored opening.

The first cabinet hit reveals all four lights. Later matches collect the corresponding colors, and the last light releases the cabinet's four cells. The emerald pillars use the approved continuous crystal artwork and fixed bases. Pillar hits shorten the crystal without stretching the texture, and the resulting fragments scatter and fall. New tiles enter from the top.

Unity checked three pillar heights on the GPU and verified independent obstacle damage, collection counts, refill and saved-attempt recovery. The Level 37, 44 and 45 regression suites and the campaign saved-definition suite passed. The realme run used Android input for the tap outside the board and the opening swipe, then replayed a checked route at normal animation speed. It collected all 36 lights and removed both pillars in {native['routeActions']} moves with {native['routeMovesLeft']} left. Retry, cabinet light flights and falling emerald fragments passed with zero audited display or runtime faults across {device['frames']} frames. The phone is ready for manual Level 46 play. This automated route establishes solvability. Player difficulty remains to be assessed through playtesting.
"""
figures=[
    ('../../Review362/Phone/opening.png','Earlier local preview'),
    ('Phone/ManualOpening.png','Current opening on the realme'),
    ('Phone/CabinetLights.png','Cabinet lights revealed'),
    ('Phone/PillarShards.png','Emerald impact and scatter'),
    ('Phone/FallingShards.png','Fragments during the late fade'),
    ('Phone/Final.png','All objectives complete'),
]
for picture,caption in figures:
    if not (out/picture).exists():
        assert picture.startswith('..'), picture
figures=[(p,c) for p,c in figures if (out/p).exists()]
page = """<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Level 46 Lantern Vault</title><style>body{margin:0;background:#edf4fb;color:#183049;font:16px/1.6 system-ui}main{max-width:1100px;margin:auto;padding:24px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:16px}figure{margin:0;padding:12px;background:white;border-radius:12px}img{width:100%;max-height:800px;object-fit:contain}figcaption{font-weight:600}</style>
<main><h1>Level 46 Lantern Vault</h1>"""
page += ''.join(f'<p>{html.escape(paragraph)}</p>' for paragraph in summary.strip().split('\n\n'))
page += '<section>'+''.join(f'<figure><img src="{html.escape(p)}" alt="{html.escape(c)}"><figcaption>{html.escape(c)}</figcaption></figure>' for p,c in figures)+'</section></main></html>'
(out/'Comparison.html').write_text(page,encoding='utf-8')
docs=root/'Codex_Handoff/Documentation'
(docs/'459_LEVEL46_LANTERN_VAULT_REVIEW.md').write_text(
    '# Level 46 Lantern Vault\n\n'+summary+
    '\nThe previous Level 46 definition is archived under its original hash. The source changes are in the Level 46 JSON, the obstacle definition guards, the pillar renderer and the versioned level resolver. The separate Android preview is built from the qualified Unity 6 clone. Source model and GPU checks use the pinned Unity 2022 editor.\n\n'
    '[Visual evidence](../../Verification/Evidence/GoldenHeart/Review459/Comparison.html)\n\n'
    f'APK `{apk}`\n\nSHA-256 `{sha(apk)}`\n',encoding='utf-8')
entry = (
    '18 November 2026. Level 45 approved by the owner. Level 46 is ready for review in the separate Review 459 preview. '
    'The local Lantern Vault layout has 90 cells, 24 moves, 36 colored lights and two emerald pillars. '
    'The opening uses ordinary tiles, the cabinet lights collect by color, the pillars shorten without stretching and refill enters from the top. '
    f'The realme route cleared in {native["routeActions"]} moves with {native["routeMovesLeft"]} left and passed retry. '
    'Saved-definition, Level 37, Level 44 and Level 45 regression suites passed. The original Level 46 hash remains recoverable. '
    'Human difficulty awaits playtesting. See 459_LEVEL46_LANTERN_VAULT_REVIEW.md.\n\n')
for filename in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
    path=docs/filename
    data=path.read_text(encoding='utf-8-sig')
    if entry not in data:
        pos=data.index('\n')+1
        path.write_text(data[:pos]+'\n'+entry+data[pos:].lstrip('\n'),encoding='utf-8')
print('Level 46 phone, native, regression and installation evidence verified.')
