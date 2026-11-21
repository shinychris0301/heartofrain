"""Review 291 step 1: import the seven 1254x1254 Profile design-kit sprites at 1024x1024 (power of two) with
Android ASTC 6x6, keeping mipmaps, so Unity stops storing them as uncompressed RGBA32.

Usage: apply_step1_profile.py [--apply] [--project <Unity project root>]   (default: dry run on the main project)
Only the Android platform block changes: maxTextureSize 1024, textureFormat 50 (ASTC_6x6), textureCompression 1,
overridden 1. Other platforms, the source PNGs, GUIDs and mipmaps are untouched. ProfileAssets scales its
source-pixel rectangles by the imported size, so the slices keep matching (review 286 broke here).
"""
import json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = Path(sys.argv[sys.argv.index('--project') + 1]) if '--project' in sys.argv else ROOT / 'Unity'
APPLY = '--apply' in sys.argv
TEXTURES = ['Frame_Rainkeeper_R1', 'Frame_Lantern_R1', 'Frame_Garden_R1', 'Stat_Level_R1', 'Stat_Chapter_R1', 'Stat_Stars_R1', 'Stat_Progress_R1']
FOLDER = 'Assets/HeartOfTheRain/App/Profile/Art/DesignKitR1'
FORMAT = sys.argv[sys.argv.index('--format') + 1] if '--format' in sys.argv else '50'  # 50 = ASTC_6x6, 48 = ASTC_4x4
QUALITY = sys.argv[sys.argv.index('--quality') + 1] if '--quality' in sys.argv else '50'
WANT = {'maxTextureSize': '1024', 'textureFormat': FORMAT, 'textureCompression': '1', 'compressionQuality': QUALITY, 'overridden': '1', 'crunchedCompression': '0'}


def patch(text):
    lines = text.split('\n')
    at = next((i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android'), -1)
    if at < 0:
        return text, False
    changed = False
    for j in range(at + 1, len(lines)):
        l = lines[j]
        if l.startswith('  - ') or not l.startswith('    '):
            break
        key = l.strip().split(':')[0]
        if key in WANT and l.strip() != key + ': ' + WANT[key]:
            lines[j] = '    ' + key + ': ' + WANT[key]
            changed = True
    return '\n'.join(lines), changed


receipt = []
for name in TEXTURES:
    meta = PROJECT / FOLDER / (name + '.png.meta')
    raw = meta.read_bytes()
    bom = raw.startswith(b'\xef\xbb\xbf')
    new, changed = patch(raw.decode('utf-8-sig'))
    receipt.append({'texture': name, 'changed': changed})
    if changed and APPLY:
        meta.write_bytes((b'\xef\xbb\xbf' if bom else b'') + new.encode('utf-8'))
out = ROOT / 'Verification/Evidence/Review291' / ('Step1_Applied.json' if APPLY else 'Step1_DryRun.json')
out.write_text(json.dumps({'project': str(PROJECT), 'applied': APPLY, 'rows': receipt}, indent=1), encoding='utf-8')
print('apply' if APPLY else 'dry run', str(PROJECT), 'changed', sum(1 for r in receipt if r['changed']), 'of', len(receipt))
