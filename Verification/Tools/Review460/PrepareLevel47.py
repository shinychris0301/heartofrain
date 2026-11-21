"""Archive and revise the existing local Level 47 definition."""
from pathlib import Path
import hashlib
import json
import shutil
import uuid

root = Path(__file__).resolve().parents[3]
source = root / 'Unity/Assets/HeartOfTheRain'
out = root / 'Verification/Evidence/GoldenHeart/Review460'
level_path = source / 'M47/Data/Levels/C01_L047.json'
archive = source / 'Resources/HOTR_LegacyLevels460/C01_L047.json'
assert not archive.exists(), 'Previous Level 47 is already archived'
assert hashlib.sha256(level_path.read_bytes()).hexdigest() == '926ad6bba4c0304f4cbf0cf507738de2e2358eff56cc338ed28c9f60e54a87ab'

archive.parent.mkdir(parents=True)
shutil.copy2(level_path, archive)
for path, importer in [(archive, 'TextScriptImporter'), (archive.parent, 'DefaultImporter')]:
    folder = 'folderAsset: yes\n' if path.is_dir() else ''
    Path(str(path)+'.meta').write_text(
        f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n{folder}{importer}:\n'
        '  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',
        encoding='utf-8',
    )
level = json.loads(archive.read_text(encoding='utf-8-sig'))
# Hand-authored three-row tile staging above the crate bank. Swapping the
# Sun with the Leaf below it creates a four-match along the crate edge.
top_rows = {10: [2, 1, 2, 5], 9: [5, 4, 4, 1], 8: [4, 1, 4, 4]}
tiles = [p for p in level['initialTiles'] if p['x'] == 4]
tiles.extend(dict(x=x, y=y, color=color) for y, row in top_rows.items() for x, color in enumerate(row))
assert len(tiles) == 17
level.update(initialTiles=sorted(tiles,key=lambda p: (p['y'], p['x'])),
             initialPowerUps=[], refillBelowFixedObstacles=False,
             floorTransportVersion=3, ghostReleaseLimitPerTurn=-1,
             revision='Review460 Level 47: original local opening and contact-timed floor',
             obstaclePlacement='32 two-stage anchored crates and a bank of 44 Spirit Boxes.',
             cellOccupancy='93 active cells with a six-cell center passage cutout.',
             difficultyIntent='20 moves. Validate the original ordinary-tile opening in local play.',
             lesson='Open the crate bank, release spirits from the boxes and spread floor coverage through the passage.',
             validation='Local opening with 20 moves, 32 crates, 30 spirit releases and 40 floor targets.',
             balancePass=dict(status='IN_REVIEW', scope='Review460 native and device evidence records automated solvability.'))
level_path.write_text(json.dumps(level, indent=2)+'\n', encoding='utf-8')
out.mkdir(parents=True, exist_ok=True)
hashes = {f'{n:03}': hashlib.sha256((source/f'M47/Data/Levels/C01_L{n:03}.json').read_bytes()).hexdigest()
          for n in range(1,51) if n != 47}
(out/'Baseline.json').write_text(json.dumps(dict(level47SHA256=hashlib.sha256(archive.read_bytes()).hexdigest(),
                                             otherLevels=hashes), indent=2)+'\n', encoding='utf-8')
