from pathlib import Path
import hashlib
import html
import json

root = Path(__file__).resolve().parents[3]
source = root / 'Unity/Assets/HeartOfTheRain'
out = root / 'Verification/Evidence/GoldenHeart/Review460'
docs = root / 'Codex_Handoff/Documentation'
clone = Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


native = read(out / 'NativeChecks.json')
assert native['status'] == 'PASS_LEVEL47_NATIVE460' and native['engineErrors'] == 0
path = 'M47/Data/Levels/C01_L047.json'
legacy = 'Resources/HOTR_LegacyLevels460/C01_L047.json'
level = read(source / path)
previous = read(source / legacy)
baseline = read(out / 'Baseline.json')
assert digest(source / legacy) == baseline['level47SHA256']
assert all(digest(source / f'M47/Data/Levels/C01_L{key}.json') == sha
           for key, sha in baseline['otherLevels'].items())
for key in ['columns', 'rows', 'activeCells', 'obstacles', 'coveredFloorCells', 'goals', 'spawnPoints']:
    assert previous[key] == level[key], key
assert len(level['initialTiles']) == 17 and not level['initialPowerUps']

build = read(out / 'BuildB/BuildReceipt.json')
apk = Path('E:/HOTR_BuildTemp/Review460/GoldenHeart_GameplayReview460B.apk')
assert build['status'] == 'PASS_ISOLATED_REVIEW460' and build['errors'] == 0
assert digest(apk) == build['apkSha256']
for relative in [path, legacy, 'M46/Runtime/BoardModel.cs', 'App/Profile/Runtime/VersionedLevel117.cs']:
    assert digest(source / relative) == digest(clone / relative), relative

device_dir = next((out / name for name in ['Phone', 'LDPlayer'] if (out / name / 'InstalledReceipt.json').exists()), None)
device = None
if device_dir:
    device = read(device_dir / 'DeviceChecks.json')
    installed = read(device_dir / 'InstalledReceipt.json')
    manual = read(device_dir / 'ManualChecks.json')
    assert device['status'] == 'PASS_LEVEL47_DEVICE460' and installed['apkSHA256'] == build['apkSha256']
    assert all(device[key] for key in ['outsideBlockedPassed', 'finalWon', 'retryPassed', 'legacyResourcePassed'])
    assert all(device[key] == 0 for key in ['errors', 'exceptions', 'hudMismatchFrames', 'terrainMismatchFrames',
                                           'boundsViolations', 'materialFaultFrames', 'textFaultFrames'])
    assert device['actions'] == native['routeActions']
    assert (device['crates'], device['crateHits'], device['spirits'], device['retiredBoxes'], device['floorCells']) == (32, 64, 30, 44, 40)
    assert manual['status'] == 'MANUAL_LEVEL47_READY' and manual['actions'] == 0

regressions = {}
for name, filename in [('SavedDefinitions', 'VersionedLevels117.json'), ('Level46', 'NativeChecks.json'),
                       ('Level45', 'NativeChecks.json'), ('FloorAndCrates', 'NativeChecks.json'),
                       ('SpiritBoxes', 'NativeChecks.json')]:
    receipt = out / 'Regressions' / name / filename
    if receipt.exists():
        result = read(receipt)
        assert result['status'].startswith('PASS_') and not result.get('error')
        regressions[name] = result['status']

summary = [
    f"Level 47 uses the local Lantern Passage with {level['movesProposal']} moves and a central cutout. "
    "The opening replaces five preset Seekers with a locally authored ordinary-tile pattern. "
    "Players break through 32 two-hit crates, release 30 spirits from the Spirit Box bank "
    "and spread coverage to 40 more floor cells.",
    "Floor coverage updates as contact effects reach each cell. The remaining Spirit Boxes retire "
    "when the last required spirit is collected, and new tiles enter through the top. "
    "The previous Level 47 definition remains recoverable by its saved hash.",
    f"Unity verified a {native['routeActions']}-move clear with {native['routeMovesLeft']} moves left. "
    f"The native checks covered obstacle stages, saved attempts and {native['gpuSamples']} GPU samples. "
    f"{len(regressions)} targeted regression suites passed. Automated completion confirms solvability. "
    "Player difficulty awaits manual playtesting.",
]
if device:
    summary.append(
        f"The {device_dir.name} run used Android input for the tap in the cutout and the first swipe. "
        f"The checked route then cleared all three objectives at normal animation speed across "
        f"{device['frames']} audited frames. Retry passed and the separate preview was set to manual play."
    )
else:
    summary.append("The separate Android APK is built. The Android clear and retry have yet to be verified.")

figures = []
for picture, caption in [
    ('ManualOpening.png', 'Opening board'),
    ('CrateDebris.png', 'Crate debris'),
    ('SpiritFlight.png', 'Spirit collection'),
    ('FloorSpread.png', 'Spreading floor'),
    ('Final.png', 'Completed objectives'),
]:
    if device_dir and (device_dir / picture).is_file():
        figures.append((f'{device_dir.name}/{picture}', caption))
for p in sorted(out.glob('Native*.png'))[:3]:
    figures.append((p.name, f'Native GPU sample {len(figures)+1}'))
body = ''.join(f'<p>{html.escape(paragraph)}</p>' for paragraph in summary)
body += '<section>' + ''.join(
    f'<figure><img src="{html.escape(p)}" alt="{html.escape(c)}"><figcaption>{html.escape(c)}</figcaption></figure>'
    for p, c in figures
) + '</section>'
(out / 'Comparison.html').write_text(
    '<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">'
    '<title>Level 47 Lantern Passage</title><style>body{margin:0;background:#edf4fb;color:#183049;font:16px/1.6 system-ui}'
    'main{max-width:1100px;margin:auto;padding:24px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:16px}'
    'figure{margin:0;padding:12px;background:white;border-radius:12px}img{width:100%;max-height:800px;object-fit:contain}'
    'figcaption{font-weight:600}</style><main><h1>Level 47 Lantern Passage</h1>' + body + '</main></html>',
    encoding='utf-8',
)
(out / 'Findings.json').write_text(json.dumps(dict(
    level=47, status='READY_FOR_REVIEW' if device else 'ANDROID_BUILD_READY',
    native=native, device=device, regressions=regressions, apkSHA256=build['apkSha256'],
), indent=2) + '\n', encoding='utf-8')
(docs / '460_LEVEL47_LANTERN_PASSAGE_REVIEW.md').write_text(
    '# Level 47 Lantern Passage\n\n' + '\n\n'.join(summary)
    + '\n\nThe first Android test used a uniform refill height and a fixed objective ordering. The retest checks the authored entry height for each column and the order used by the Level 47 HUD. The first run is recorded in BuildA/DeviceChecks.json.'
    + '\n\n[Visual and test evidence](../../Verification/Evidence/GoldenHeart/Review460/Comparison.html)\n\n'
    + f'APK `{apk}`\n\nSHA-256 `{build["apkSha256"]}`\n', encoding='utf-8',
)
entry = (
    '18 November 2026. Level 46 approved by the owner. The Level 47 Lantern Passage has a new local opening '
    'with ordinary tiles, contact-timed floor coverage and top-entry refill. '
    f'Unity cleared in {native["routeActions"]} moves with {native["routeMovesLeft"]} left. '
    + ('The Android clear and retry passed. ' if device else 'The separate Android preview is built and awaits device checks. ')
    + 'See 460_LEVEL47_LANTERN_PASSAGE_REVIEW.md.\n\n'
)
for name in ['00_START_HERE.md', '01_STATUS_AND_DECISIONS.md']:
    p = docs / name
    data = p.read_text(encoding='utf-8-sig')
    pos = data.index('\n') + 1
    rest = data[pos:].lstrip('\n')
    if rest.startswith('18 November 2026. Level 46 approved by the owner.'):
        rest = rest.split('\n\n', 1)[1]
    p.write_text(data[:pos] + '\n' + entry + rest, encoding='utf-8')
print('Level 47 evidence verified.')
