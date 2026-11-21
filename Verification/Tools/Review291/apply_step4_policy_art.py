"""Review 291 step 4: owner-approved Android ASTC 4x4 for 19 Home and PreLevel textures whose folder import
policies force uncompressed art (about 35.7 MB of the v313 APK for the four policy folders; about 13.8 MB saving).

Usage: apply_step4_policy_art.py [--apply] [--project <Unity project root>]   (default: dry run, main project)
Per project:
  * the 19 .png.meta Android blocks: overridden, ASTC 4x4 (48), compressed, quality 50, no crunch, no alpha split,
    maxTextureSize equal to the policy's own maximum (4096 Home, 2048 PreLevel), so nothing is downscaled.
  * with --project: copies AndroidArtCompression.cs/.json (+ metas), HomeArtImportPolicy.cs and PreLevelReview.cs
    from the main project, after checking that the target's policy files equal the main project's unpatched ones.
Choice: Editor encoder comparison (PolicyArtAstc291) at ASTC 4x4 and 6x6. 6x6 left dark speckles on transparent frame
edges, so only 4x4 is used: 4x4 where it scores at least 36 dB (review 128's lowest accepted texture was 36.1 dB) and
saves at least 30 KB. Matching icon sets (four Home side buttons, five R3 nav icons) stay lossless as a set; the
active nav tab (no saving) and RewardStar (larger as ASTC) stay lossless. R4_Header, R3_Coin and R3_Lives are
clarity-registered and excluded by the Home policy itself. Source PNGs and GUIDs are not touched.
"""
import json, shutil, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAIN = ROOT / 'Unity'
PROJECT = Path(sys.argv[sys.argv.index('--project') + 1]) if '--project' in sys.argv else MAIN
APPLY = '--apply' in sys.argv
REGISTRY = 'Assets/HeartOfTheRain/App/UIClarity/Editor/AndroidArtCompression.json'
CODE = ['Assets/HeartOfTheRain/App/UIClarity/Editor/AndroidArtCompression.cs', 'Assets/HeartOfTheRain/App/UIClarity/Editor/AndroidArtCompression.cs.meta',
        REGISTRY, REGISTRY + '.meta']
POLICIES = ['Assets/HeartOfTheRain/App/Home/Editor/HomeArtImportPolicy.cs', 'Assets/HeartOfTheRain/App/PreLevel/Editor/PreLevelReview.cs']
WANT = {'textureFormat': '48', 'textureCompression': '1', 'compressionQuality': '50', 'overridden': '1', 'crunchedCompression': '0', 'allowsAlphaSplitting': '0'}


def read(p):
    raw = p.read_bytes(); bom = raw.startswith(b'\xef\xbb\xbf'); text = raw.decode('utf-8-sig'); crlf = '\r\n' in text
    return text.replace('\r\n', '\n'), bom, crlf


def write(p, text, bom, crlf):
    p.write_bytes((b'\xef\xbb\xbf' if bom else b'') + (text.replace('\n', '\r\n') if crlf else text).encode('utf-8'))


def patch_meta(text, policy_max):
    lines = text.split('\n')
    top = next(l for l in lines if l.startswith('  maxTextureSize: '))
    assert top.split(': ')[1] == policy_max, ('policy maximum differs', top)
    want = dict(WANT, maxTextureSize=policy_max)
    at = next(i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android')
    changed = False
    for j in range(at + 1, len(lines)):
        l = lines[j]
        if l.startswith('  - ') or not l.startswith('    '):
            break
        key = l.strip().split(':')[0]
        if key in want and l.strip() != key + ': ' + want[key]:
            lines[j] = '    ' + key + ': ' + want[key]; changed = True
    return '\n'.join(lines), changed


receipt = {'project': str(PROJECT), 'applied': APPLY, 'metas': [], 'code': []}
if PROJECT != MAIN:
    for rel in POLICIES:
        target = (PROJECT / rel).read_bytes()
        unpatched = subprocess.run(['git', 'show', 'HEAD:Unity/' + rel], cwd=ROOT, capture_output=True).stdout
        assert target == unpatched or target == (MAIN / rel).read_bytes(), 'target policy differs from main project: ' + rel
    for rel in CODE + POLICIES:
        same = (PROJECT / rel).exists() and (PROJECT / rel).read_bytes() == (MAIN / rel).read_bytes()
        receipt['code'].append({'file': rel, 'changed': not same})
        if APPLY and not same:
            (PROJECT / rel).parent.mkdir(parents=True, exist_ok=True); shutil.copy2(MAIN / rel, PROJECT / rel)
entries = json.loads((MAIN / REGISTRY).read_text(encoding='utf-8'))['entries']
assert len(entries) == 19 and all(e['androidFormat'] == 'ASTC_4x4' for e in entries)
for e in entries:
    rel = e['path']; policy_max = '4096' if '/App/Home/' in rel else '2048'
    meta = PROJECT / (rel + '.meta')
    text, bom, crlf = read(meta)
    new, changed = patch_meta(text, policy_max)
    receipt['metas'].append({'path': rel, 'max': policy_max, 'changed': changed})
    if APPLY and changed:
        write(meta, new, bom, crlf)
name = ('Step4_Applied' if APPLY else 'Step4_DryRun') + ('' if PROJECT == MAIN else '_' + PROJECT.parent.name)
(ROOT / 'Verification/Evidence/Review291' / (name + '.json')).write_text(json.dumps(receipt, indent=1), encoding='utf-8')
print('apply' if APPLY else 'dry run', PROJECT, 'metas changed', sum(r['changed'] for r in receipt['metas']), 'code files changed', sum(r['changed'] for r in receipt['code']))
