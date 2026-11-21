"""Review 291 step 5: the three Profile banners (2172x724, about 5.4 MB each in the v313 APK) import on Android at
1024x341 ASTC 4x4 with mipmaps off and bilinear filtering, instead of 2172x724 uncompressed RGB24 with mipmaps.

Usage: apply_step5_banners.py [--apply] [--project <Unity project root>]   (default: dry run, main project)
Why this is safe without mipmaps: Profile and Account draw the banners from the whole texture through RawImage.uvRect,
using only the texture aspect ratio (ProfilePage.Cover, AccountModal), at most about 545 px wide on a 720 px phone.
At 1024 that is about 0.53x, where bilinear needs no mip chain; on a 1440 px phone it is about 1.06x.
Non-square NPOT art with mipmaps cannot be compressed at all (Unity stores it uncompressed), and ETC2 at 1024x341
also fell back to RGB24 in the Editor, so ASTC 4x4 it is. Render scores against an ideal downscale at 360-1090 px
(Step5_BannerRenderVsIdeal.json): within -1.05..+1.0 dB of today's import, better at the phone's own banner size.
Per project: the three .png.meta files get enableMipMap 0, filterMode 1 (bilinear) and an Android block with
maxTextureSize 1024, textureFormat 48 (ASTC_4x4), textureCompression 1, overridden 1. Source PNGs, GUIDs,
sprite settings and the other platforms' formats are unchanged (mipmaps are a shared setting, so iOS and
Standalone also lose them; only Android ships). Manual tools that would undo this if re-run: ReleaseTexturePolicy284
with HOTR_REVIEW284_APPLY=1 (ETC2 at 4096) and ProfileClarityTools Fix / ProfileClarityReview.Apply (mipmaps on).
"""
import json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = Path(sys.argv[sys.argv.index('--project') + 1]) if '--project' in sys.argv else ROOT / 'Unity'
APPLY = '--apply' in sys.argv
ART = 'Assets/HeartOfTheRain/App/Profile/Art/DesignKitR1/'
NAMES = {'Banner_Village_R3': '55b8f35884e7476a84ea71db982c8552', 'Banner_Twilight_R3': '36fb16a8a82b401ea7601a8f47df358c', 'Banner_Lantern_R3': 'e17278db213440a481872290d18147e6'}
ANDROID = {'maxTextureSize': '1024', 'textureFormat': '48', 'textureCompression': '1', 'overridden': '1', 'crunchedCompression': '0', 'allowsAlphaSplitting': '0'}


def patch(text):
    lines = text.split('\n'); changed = []
    def setkey(i, key, value):
        if lines[i].strip() != key + ': ' + value:
            lines[i] = lines[i].split(key + ':')[0] + key + ': ' + value; changed.append(key)
    mip = [i for i, l in enumerate(lines) if l.strip().startswith('enableMipMap:')]
    filt = [i for i, l in enumerate(lines) if l.startswith('    filterMode:')]
    assert len(mip) == 1 and len(filt) == 1, 'unexpected meta layout'
    setkey(mip[0], 'enableMipMap', '0'); setkey(filt[0], 'filterMode', '1')
    at = next(i for i, l in enumerate(lines) if l.strip() == 'buildTarget: Android')
    for j in range(at + 1, len(lines)):
        if lines[j].startswith('  - ') or not lines[j].startswith('    '):
            break
        key = lines[j].strip().split(':')[0]
        if key in ANDROID:
            setkey(j, key, ANDROID[key])
    return '\n'.join(lines), changed


receipt = {'project': str(PROJECT), 'applied': APPLY, 'metas': []}
for name, guid in NAMES.items():
    meta = PROJECT / (ART + name + '.png.meta')
    raw = meta.read_bytes(); bom = raw.startswith(b'\xef\xbb\xbf'); text = raw.decode('utf-8-sig'); crlf = '\r\n' in text
    text = text.replace('\r\n', '\n')
    assert ('guid: ' + guid) in text, 'GUID mismatch ' + name
    new, changed = patch(text)
    receipt['metas'].append({'path': ART + name + '.png', 'changed': changed})
    if APPLY and changed:
        meta.write_bytes((b'\xef\xbb\xbf' if bom else b'') + (new.replace('\n', '\r\n') if crlf else new).encode('utf-8'))
name = ('Step5_Applied' if APPLY else 'Step5_DryRun') + ('' if PROJECT == ROOT / 'Unity' else '_' + PROJECT.parent.name)
(ROOT / 'Verification/Evidence/Review291' / (name + '.json')).write_text(json.dumps(receipt, indent=1), encoding='utf-8')
print('apply' if APPLY else 'dry run', PROJECT, [(Path(r['path']).stem, r['changed']) for r in receipt['metas']])
