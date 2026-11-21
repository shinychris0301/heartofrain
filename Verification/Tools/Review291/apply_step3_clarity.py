"""Review 291 step 3: the eight 1254x1254 clarity-registered artworks import on Android at 1024x1024 ASTC 4x4
with mipmaps, instead of 1254 RGBA32 (about 20 MB of the v313 APK). ASTC 4x4, not 6x6: against an ideal
downscale 6x6 lost up to 3.3 dB on this clarity art, 4x4 scored at least as close as the current import at most sizes.

Usage: apply_step3_clarity.py [--apply] [--project <Unity project root>]   (default: dry run, main project)
Changes per project:
  * UIClarityRegistry.json: the eight entries gain "androidMax": 1024 and "androidFormat": "ASTC_4x4"; the
    clarity guard then requires exactly that on Android and keeps the lossless rule everywhere else.
  * the eight .png.meta Android blocks: maxTextureSize 1024, textureFormat 48 (ASTC_4x4), compressed, overridden.
  * UIClarityGuard.cs: optional androidMax/androidFormat per entry (audit and apply); entries without them are
    unchanged (patched by patch_clarity_guard.py, which this script calls).
Not touched: the other 53 entries (flat no-mip art already zips to 3.2 MB, ASTC would grow it; non-square
mipmapped art cannot be compressed without turning mipmaps off; small squares gain nothing), source PNGs, GUIDs.
Every runtime user places these sprites in fixed layout boxes (Simple images, preserveAspect, no borders, full-rect
meshes, no atlases), and Unity keeps sprite world bounds when the max size shrinks the import.
"""
import json, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = Path(sys.argv[sys.argv.index('--project') + 1]) if '--project' in sys.argv else ROOT / 'Unity'
APPLY = '--apply' in sys.argv
ART = 'Assets/HeartOfTheRain/App/'
TEXTURES = ['NoMovesDesign/Art/SP_CoinPouch.png', 'DailyGiftDesign/Art/DG_Gift_Chest.png', 'WellworksDesign/Art/Reward_Golden_Seeker.png',
            'GameplayLoadingDesign/Art/Rainbow_Orb_Original.png', 'AccountDesign/Art/Close.png', 'NoMovesDesign/Art/LifeLostHeart.png',
            'DailyGiftDesign/Art/Reward_Hammer.png', 'GameplayLoadingDesign/Art/Rain_Seeker_Original.png']
REGISTRY = PROJECT / ART / 'UIClarity/Editor/UIClarityRegistry.json'
WANT = {'maxTextureSize': '1024', 'textureFormat': '48', 'textureCompression': '1', 'compressionQuality': '50', 'overridden': '1', 'crunchedCompression': '0', 'allowsAlphaSplitting': '0'}


def read(p):
    raw = p.read_bytes(); bom = raw.startswith(b'\xef\xbb\xbf'); text = raw.decode('utf-8-sig'); crlf = '\r\n' in text
    return text.replace('\r\n', '\n'), bom, crlf


def write(p, text, bom, crlf):
    if crlf:
        text = text.replace('\n', '\r\n')
    p.write_bytes((b'\xef\xbb\xbf' if bom else b'') + text.encode('utf-8'))


def patch_meta(text):
    lines = text.split('\n')
    at = next(i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android')
    changed = False
    for j in range(at + 1, len(lines)):
        l = lines[j]
        if l.startswith('  - ') or not l.startswith('    '):
            break
        key = l.strip().split(':')[0]
        if key in WANT and l.strip() != key + ': ' + WANT[key]:
            lines[j] = '    ' + key + ': ' + WANT[key]; changed = True
    return '\n'.join(lines), changed


receipt = {'project': str(PROJECT), 'applied': APPLY, 'metas': [], 'registry': []}
text, bom, crlf = read(REGISTRY)
data = json.loads(text)
for rel in TEXTURES:
    path = ART + rel
    entry = next(e for e in data['assets'] if e['path'] == path)
    assert entry['width'] == entry['height'] == 1254 and entry['mipmaps'], path
    anchor = '      "path": "' + path + '",'
    assert text.count(anchor) == 1, path
    start = text.index(anchor); end = text.index('\n    }', start)
    block = text[start:end]
    if '"androidMax"' not in block:
        new_block = block.replace('      "mipmaps": true,', '      "mipmaps": true,\n      "androidMax": 1024,\n      "androidFormat": "ASTC_4x4",')
        assert new_block != block, path
        text = text[:start] + new_block + text[end:]
        receipt['registry'].append({'path': path, 'changed': True})
    else:
        receipt['registry'].append({'path': path, 'changed': False})
    meta = PROJECT / (path + '.meta')
    mtext, mbom, mcrlf = read(meta)
    new, changed = patch_meta(mtext)
    receipt['metas'].append({'path': path, 'changed': changed})
    if APPLY and changed:
        write(meta, new, mbom, mcrlf)
json.loads(text)  # still valid JSON
if APPLY:
    write(REGISTRY, text, bom, crlf)
    guard = subprocess.run([sys.executable, str(Path(__file__).with_name('patch_clarity_guard.py')), str(PROJECT)], capture_output=True, text=True)
    receipt['guard'] = (guard.stdout + guard.stderr).strip()
    if guard.returncode:
        raise SystemExit('guard patch failed: ' + receipt['guard'])
out = ROOT / 'Verification/Evidence/Review291' / ('Step3_Applied' if APPLY else 'Step3_DryRun')
out = out.with_name(out.name + ('' if PROJECT == ROOT / 'Unity' else '_' + PROJECT.parent.name) + '.json')
out.write_text(json.dumps(receipt, indent=1), encoding='utf-8')
print('apply' if APPLY else 'dry run', PROJECT, 'metas changed', sum(r['changed'] for r in receipt['metas']), 'registry entries changed', sum(r['changed'] for r in receipt['registry']), receipt.get('guard', ''))
