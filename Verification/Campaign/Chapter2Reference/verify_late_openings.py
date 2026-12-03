"""Compare the late campaign catalog, draft and photographed opening cells."""
import argparse
import hashlib
import json
import re
from pathlib import Path

from PIL import Image

from convert_layouts import COLORS, DRAFTS, HERE, ROOT, convert


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def pixel_color(hue):
    if hue < 13 or hue > 241:
        return 'r'
    if hue < 48:
        return 'y'
    if hue < 116:
        return 'g'
    if hue < 184:
        return 'b'
    return None


def check_visible_colors(ledger, level):
    # The normal Level 79 photo shows event pieces over five cells. The ledger
    # pins an earlier frame of the same opening before those pieces appeared.
    source = (next(s for s in ledger['sources'] if 'L79_PreEvent' in s['path'])
              if ledger['level'] == 79 else ledger['sources'][0])
    ordinary = {(c['x'], c['y']): c['color'] for c in level['initialTiles']}
    origin_x, origin_y = ledger['geometry']['firstCellCenter']
    pitch_x, pitch_y = ledger['geometry']['pitch']
    observed = obscured = 0
    with Image.open(ROOT / source['path']) as photo:
        pixels = photo.convert('HSV')
        for row, line in enumerate(ledger['gridTopDown']):
            for x, symbol in enumerate(line):
                position = (x, level['rows'] - 1 - row)
                if symbol == '?':
                    obscured += 1
                    assert ordinary[position] in COLORS.values()
                if symbol not in COLORS:
                    continue
                cx, cy = round(origin_x + pitch_x*x), round(origin_y + pitch_y*row)
                sample = (pixels.getpixel((px, py)) for px in range(cx-5, cx+6) for py in range(cy-5, cy+6))
                votes = sum(pixel_color(h) == symbol for h, s, v in sample if s > 90 and v > 75)
                assert votes >= 70 and ordinary[position] == COLORS[symbol], (ledger['level'], x, row, symbol, votes)
                observed += 1
    return observed, obscured


def verify():
    game = ROOT / 'Unity/Assets/HeartOfTheRain'
    catalog = (game / 'M48/M48Chapter01Boards.asset').read_text('utf8')
    slots = re.findall(r'^  - \{fileID: 4900000, guid: ([0-9a-f]{32}), type: 3\}$', catalog, re.M)
    protected = json.loads((DRAFTS / 'Level073DeviceReview/ProtectedLevels.json').read_bytes())
    protected_files = [f for f in protected['files'] if (m := re.search(r'C0[12]_L(\d{3})(?:_\w+)?\.json(?:\.meta)?$', f['path']))
                       and int(m.group(1)) <= 72]
    assert protected_files and all(sha(ROOT / f['path']) == f['sha256'] for f in protected_files)
    report = {'protectedDefinitionAndMetaFiles': len(protected_files), 'levels': []}
    for number in range(73, 101):
        ledger_path = HERE / 'Layouts' / f'Level{number:03}.json'
        ledger = json.loads(ledger_path.read_bytes())
        draft = DRAFTS / f'C02_L{number:03}.json'
        live = game / 'M47/Data/Levels' / draft.name
        assert live.read_bytes() == draft.read_bytes(), number
        guid = re.search(r'^guid: (\w+)$', Path(str(live) + '.meta').read_text(), re.M).group(1)
        assert slots[number-1] == guid, number
        level = json.loads(live.read_bytes())
        assert convert(ledger, level) == level, number
        observed, obscured = check_visible_colors(ledger, level)
        assert len(level['initialTiles']) == observed + obscured, number
        assert all(cell['color'] in COLORS.values() for cell in level['initialTiles'])
        report['levels'].append(dict(level=number, definitionSHA256=sha(live), ledgerSHA256=sha(ledger_path),
            moves=level['movesProposal'], cells=len(level['activeCells']), obstacleRoots=len(level['obstacles']),
            visibleColors=observed, obscuredColors=obscured, sourceBindings=len(ledger['sources'])))
    return report


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path)
    args = parser.parse_args()
    data = verify()
    if args.output:
        args.output.write_text(json.dumps(data, indent=2) + '\n', 'utf8')
    print('Verified 28 catalog slots and source ledgers,',
          sum(item['visibleColors'] for item in data['levels']), 'photographed ordinary colors and',
          data['protectedDefinitionAndMetaFiles'], 'earlier definition and metadata files.')
