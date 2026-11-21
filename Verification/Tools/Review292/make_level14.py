"""Author an isolated Level 14 opening from the retained native reference.

The visible reference has 9x11 cells, 27 moves, two vertical gray rods,
66 violet cells and one playable gem column. Rod color and hit rules use
HOTR's established Amethyst/Emerald variant; hidden reference rules are not
claimed. The existing story title and beat remain unchanged.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L014_VioletCandidate_R1.json"
META = OUT.with_suffix(OUT.suffix + ".meta")
RIGHT_COLUMN_TOP_TO_BOTTOM = (4, 4, 2, 4, 2, 2, 4, 4, 2, 4, 2)

level = {
    "schemaVersion": 4,
    "revision": "HOTR Level 14 Violet-pillar local candidate R1",
    "id": "C01_L014",
    "chapter": 1,
    "levelInChapter": 14,
    "globalLevel": 14,
    "name": "Eastern Drain",
    "storyBeat": "Remove broken masonry",
    "columns": 9,
    "rows": 11,
    "coordinateSystem": "bottom_left_y_up",
    "activeCells": [dict(x=x, y=y) for y in range(11) for x in range(9)],
    "initialTiles": [dict(x=8, y=10-row, color=color)
                     for row, color in enumerate(RIGHT_COLUMN_TOP_TO_BOTTOM)],
    "obstacles": (
        [dict(x=x, y=y, family="violet", hp=1)
         for y in range(11) for x in (1, 2, 3, 5, 6, 7)]
        + [dict(x=x, y=0, family="emerald", hp=11, color=3)
           for x in (0, 4)]
    ),
    "anchoredCrates": False,
    "activeColors": [1, 2, 4, 5],
    "tileSeed": 292014,
    "spawnPoints": [dict(x=x, y=10) for x in range(9)],
    "coveredFloorCells": [],
    "deliveryExits": [],
    "mossRegrowth": {"enabled": False},
    "movesProposal": 27,
    "goals": [dict(family="emerald", count=2), dict(family="violet", count=66)],
}

assert len(level["activeCells"]) == 99
assert len(level["initialTiles"]) == 11
assert len(level["obstacles"]) == 68
if not str(OUT.resolve()).lower().startswith("e:\\"):
    raise RuntimeError("Candidate must stay on E:")
OUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
if not META.exists():
    META.write_text(
        "fileFormatVersion: 2\n"
        "guid: 40978a64b6ad43a589c9eacb177a3014\n"
        "TextScriptImporter:\n  externalObjects: {}\n  userData:\n"
        "  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8"
    )
print(OUT)
