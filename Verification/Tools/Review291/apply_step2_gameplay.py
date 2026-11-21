"""Review 291 step 2: give the 28 remaining non-power-of-two gameplay sprites (all square) a power-of-two
Android import size so Unity can GPU-compress them with mipmaps instead of storing RGBA32.

Usage: apply_step2_gameplay.py [--apply] [--project <Unity project root>] [--list <file>]   (default: dry run, main project)
Only the Android platform block changes: maxTextureSize (largest power of two not above the source size),
textureFormat (ASTC 6x6 for 1024, ASTC 4x4 for 512 and below: 6x6 lost 3-5 dB on the 512 boosters and seekers at icon size), textureCompression 1, overridden 1. Source PNGs,
GUIDs, mipmaps and other platforms are untouched. Every runtime user of these sprites sizes them from the
texture itself (whole-texture bodies with canvasCells, Image.preserveAspect, normalized goal-icon bounds),
and Unity keeps the world bounds of a sprite when the max size shrinks it (measured in review 291).
--list writes the asset paths (one per line) for the Editor probes and exits.
"""
import json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = Path(sys.argv[sys.argv.index('--project') + 1]) if '--project' in sys.argv else ROOT / 'Unity'
APPLY = '--apply' in sys.argv
G2 = json.loads((ROOT / 'Verification/Evidence/Review291/Step1_G2.json').read_text(encoding='utf-8-sig'))
ROWS = [r for r in G2 if '/Profile/' not in r['path']]


def target(size):
    p = 1
    while p * 2 <= size:
        p *= 2
    return p


def patch(text, want):
    lines = text.split('\n')
    at = next((i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android'), -1)
    if at < 0:
        raise SystemExit('no Android platform block')
    changed = False
    for j in range(at + 1, len(lines)):
        l = lines[j]
        if l.startswith('  - ') or not l.startswith('    '):
            break
        key = l.strip().split(':')[0]
        if key in want and l.strip() != key + ': ' + want[key]:
            lines[j] = '    ' + key + ': ' + want[key]
            changed = True
    return '\n'.join(lines), changed


if '--list' in sys.argv:
    Path(sys.argv[sys.argv.index('--list') + 1]).write_text('\n'.join(r['path'] for r in ROWS) + '\n', encoding='utf-8')
    raise SystemExit(0)
receipt = []
for r in ROWS:
    size = target(r['w'])
    want = {'maxTextureSize': str(size), 'textureFormat': '50' if size >= 1024 else '48', 'textureCompression': '1',
            'compressionQuality': '50', 'overridden': '1', 'crunchedCompression': '0'}
    meta = PROJECT / (r['path'] + '.meta')
    raw = meta.read_bytes(); bom = raw.startswith(b'\xef\xbb\xbf'); crlf = b'\r\n' in raw
    text = raw.decode('utf-8-sig').replace('\r\n', '\n')
    new, changed = patch(text, want)
    if crlf:
        new = new.replace('\n', '\r\n')
    receipt.append({'texture': r['path'], 'source': r['w'], 'max': size, 'format': 'ASTC_6x6' if size >= 1024 else 'ASTC_4x4', 'changed': changed})
    if changed and APPLY:
        meta.write_bytes((b'\xef\xbb\xbf' if bom else b'') + new.encode('utf-8'))
out = ROOT / 'Verification/Evidence/Review291' / ('Step2_Applied.json' if APPLY else 'Step2_DryRun.json')
out.write_text(json.dumps({'project': str(PROJECT), 'applied': APPLY, 'rows': receipt}, indent=1), encoding='utf-8')
print('apply' if APPLY else 'dry run', str(PROJECT), 'changed', sum(1 for r in receipt if r['changed']), 'of', len(receipt))
