"""Review 291: give the textures Unity was silently importing as RGBA32 an explicit Android ASTC 4x4 override.

Only textures without mipmaps (group G1) and power-of-two textures (G0) from CompressibleNow.json: for those the
override takes effect without any size or pixel change. Usage: apply_astc_g1.py [--apply]  (default is a dry run).
"""
import json, re, sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
LIST = ROOT / 'Verification/Evidence/Review291/CompressibleNow.json'
APPLY = '--apply' in sys.argv
ASTC_4X4 = 48
WANT = {'textureFormat': str(ASTC_4X4), 'textureCompression': '1', 'overridden': '1', 'crunchedCompression': '0'}


def android_block(max_size):
    return ('  - serializedVersion: 4\n    buildTarget: Android\n    maxTextureSize: %d\n    resizeAlgorithm: 0\n    textureFormat: %d\n'
            '    textureCompression: 1\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 1\n'
            '    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n    forceMaximumCompressionQuality_BC6H_BC7: 0\n') % (max_size, ASTC_4X4)


def patch(meta_text):
    lines = meta_text.split('\n')
    at = next((i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android'), -1)
    if at >= 0:
        changed = False
        for j in range(at, len(lines)):
            l = lines[j]
            if j > at and (l.startswith('  - ') or not l.startswith('    ')):
                break
            key = l.strip().split(':')[0]
            if key in WANT and l.strip() != key + ': ' + WANT[key]:
                lines[j] = '    ' + key + ': ' + WANT[key]
                changed = True
        return '\n'.join(lines), changed, 'edited'
    if '  platformSettings:\n' not in meta_text:
        return meta_text, False, 'no platformSettings'
    default_max = re.search(r'buildTarget: DefaultTexturePlatform\n\s+maxTextureSize: (\d+)', meta_text)
    max_size = int(default_max.group(1)) if default_max else 2048
    end = re.search(r'\n  platformSettings:\n(?:  - .*\n|    .*\n)*', meta_text)
    insert_at = end.end()
    return meta_text[:insert_at] + android_block(max_size) + meta_text[insert_at:], True, 'added'


data = json.load(open(LIST, encoding='utf-8'))
rows = data['G1'] + data['G0']
receipt = []
for row in rows:
    meta = ROOT / 'Unity' / (row['path'] + '.meta')
    raw = meta.read_bytes()
    bom = raw.startswith(b'\xef\xbb\xbf')
    text = raw.decode('utf-8-sig')
    new, changed, how = patch(text)
    receipt.append({'path': row['path'], 'action': how, 'changed': changed, 'mb': row['mb']})
    if changed and APPLY:
        meta.write_bytes((b'\xef\xbb\xbf' if bom else b'') + new.encode('utf-8'))
json.dump({'applied': APPLY, 'textures': len(rows), 'changed': sum(1 for r in receipt if r['changed']), 'rows': receipt},
          open(LIST.parent / ('AstcG1_Applied.json' if APPLY else 'AstcG1_DryRun.json'), 'w'), indent=1)
print('apply' if APPLY else 'dry run', len(rows), Counter(r['action'] for r in receipt), 'changed', sum(1 for r in receipt if r['changed']))
