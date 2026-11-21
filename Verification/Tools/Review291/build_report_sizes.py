"""Where the release APK's bytes come from, read from the Unity build report in the signed build log.

Usage: build_report_sizes.py <Unity build log> [project root]
Parses "Used Assets and files from the Resources folder, sorted by uncompressed size", joins each
texture with its .meta Android import settings and PNG dimensions, and writes a JSON + Markdown
summary to Verification/Evidence/Review291/.
"""
import json, re, struct, sys
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
LOG = Path(sys.argv[1]); PROJECT = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / 'Unity'
OUT = ROOT / 'Verification/Evidence/Review291'
UNITS = {'kb': 1 / 1024, 'mb': 1.0, 'gb': 1024.0}

def png_size(path):
    try:
        with open(path, 'rb') as f:
            head = f.read(24)
        if head[:8] == b'\x89PNG\r\n\x1a\n':
            w, h = struct.unpack('>II', head[16:24]); return w, h
    except OSError:
        pass
    return None, None

def android_settings(meta_path):
    try:
        text = meta_path.read_text('utf-8', 'replace')
    except OSError:
        return {}
    out = {'npot': None, 'mipmaps': None, 'readable': None, 'android': None, 'default': None, 'maxSize': None}
    m = re.search(r'enableMipMap: (\d)', text); out['mipmaps'] = m and m.group(1) == '1'
    m = re.search(r'isReadable: (\d)', text); out['readable'] = m and m.group(1) == '1'
    m = re.search(r'maxTextureSize: (\d+)', text); out['maxSize'] = m and int(m.group(1))
    blocks = re.split(r'\n\s*- serializedVersion: \d+\n', text)
    for b in blocks:
        bt = re.search(r'buildTarget: (\w+)', b); tf = re.search(r'textureFormat: (-?\d+)', b); ov = re.search(r'overridden: (\d)', b)
        ms = re.search(r'maxTextureSize: (\d+)', b); cq = re.search(r'textureCompression: (\d)', b)
        if not bt: continue
        entry = {'format': int(tf.group(1)) if tf else None, 'overridden': ov and ov.group(1) == '1', 'maxSize': ms and int(ms.group(1)), 'compression': cq and int(cq.group(1))}
        if bt.group(1) == 'Android': out['android'] = entry
        elif bt.group(1) == 'DefaultTexturePlatform': out['default'] = entry
    return out

FORMAT_NAMES = {-1: 'Automatic', 1: 'Alpha8', 3: 'RGB24', 4: 'RGBA32', 5: 'ARGB32', 7: 'RGB565', 13: 'RGBA4444', 34: 'ETC_RGB4', 45: 'ETC2_RGB4', 46: 'ETC2_RGB4_PUNCHTHROUGH', 47: 'ETC2_RGBA8', 48: 'ASTC_4x4', 49: 'ASTC_5x5', 50: 'ASTC_6x6', 51: 'ASTC_8x8', 52: 'ASTC_10x10', 53: 'ASTC_12x12', 64: 'ETC2_RGBA8Crunched', 65: 'ASTC_HDR_4x4'}

lines = LOG.read_text('utf-8', 'replace').splitlines()
start = next(i for i, l in enumerate(lines) if l.startswith('Used Assets and files from the Resources folder'))
rows = []
seen = set()
for l in lines[start + 1:]:
    m = re.match(r'\s*([\d.]+) (kb|mb|gb)\s+([\d.]+)%\s+(\S.*)$', l)
    if not m:
        if rows: break
        continue
    size = float(m.group(1)) * UNITS[m.group(2)]; path = m.group(4).strip()
    if path in seen: continue
    seen.add(path); rows.append((size, path))
total = sum(s for s, _ in rows)
by_ext = defaultdict(float); by_top = defaultdict(float); textures = []
for size, path in rows:
    ext = Path(path).suffix.lower() or '(none)'; by_ext[ext] += size
    parts = path.split('/'); top = '/'.join(parts[:4]) if parts[0] == 'Assets' else '/'.join(parts[:2]); by_top[top] += size
    if ext in ('.png', '.jpg', '.jpeg', '.psd', '.tga', '.exr'):
        full = PROJECT / path; w, h = png_size(full); s = android_settings(Path(str(full) + '.meta'))
        a = s.get('android') or {}; d = s.get('default') or {}
        fmt = a.get('format') if a.get('overridden') else d.get('format')
        textures.append({'mb': round(size, 2), 'path': path, 'w': w, 'h': h, 'androidOverridden': bool(a.get('overridden')), 'format': FORMAT_NAMES.get(fmt, str(fmt)),
                         'maxSize': a.get('maxSize') if a.get('overridden') else d.get('maxSize'), 'mipmaps': s.get('mipmaps'), 'readable': s.get('readable'),
                         'estimatedRgba32Mb': round(w * h * 4 / 1048576, 2) if w else None})
textures.sort(key=lambda t: -t['mb'])
by_format = defaultdict(lambda: [0, 0.0])
for t in textures: by_format[t['format']][0] += 1; by_format[t['format']][1] += t['mb']
summary = {'log': str(LOG), 'usedAssets': len(rows), 'totalMb': round(total, 1), 'byExtensionMb': {k: round(v, 1) for k, v in sorted(by_ext.items(), key=lambda kv: -kv[1])},
           'byFolderMb': {k: round(v, 1) for k, v in sorted(by_top.items(), key=lambda kv: -kv[1])[:40]},
           'texturesByFormat': {k: {'count': v[0], 'mb': round(v[1], 1)} for k, v in sorted(by_format.items(), key=lambda kv: -kv[1][1])},
           'textures': textures}
OUT.mkdir(parents=True, exist_ok=True)
(OUT / 'BuildReportSizes313.json').write_text(json.dumps(summary, indent=1), encoding='utf-8')
md = ['# Release 313 build report: uncompressed asset sizes', '', f'Used assets: {len(rows)}; total {total:.1f} MB uncompressed (textures dominate; the APK compresses them about 3.5x).', '', '## By texture format (uncompressed MB in the build)', '', '| Format | Textures | MB |', '| --- | ---: | ---: |']
md += [f'| {k} | {v["count"]} | {v["mb"]:.1f} |' for k, v in summary['texturesByFormat'].items()]
md += ['', '## Top 60 textures', '', '| MB | Size | Format | Max | Mip | Path |', '| ---: | --- | --- | ---: | --- | --- |']
md += [f'| {t["mb"]:.1f} | {t["w"]}x{t["h"]} | {t["format"]} | {t["maxSize"]} | {"y" if t["mipmaps"] else "n"} | {t["path"].replace("Assets/HeartOfTheRain/", "")} |' for t in textures[:60]]
md += ['', '## By folder (top 25)', '', '| MB | Folder |', '| ---: | --- |'] + [f'| {v:.1f} | {k} |' for k, v in list(summary['byFolderMb'].items())[:25]]
(OUT / 'BuildReportSizes313.md').write_text('\n'.join(md) + '\n', encoding='utf-8')
print(json.dumps({'usedAssets': len(rows), 'totalMb': round(total, 1), 'byExt': dict(list(summary['byExtensionMb'].items())[:6]), 'byFormat': summary['texturesByFormat']}, indent=0))
