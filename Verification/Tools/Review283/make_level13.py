"""Author a local Level 13 opening from the retained 9x11 capture.

Observed: 39 moves, four tall green actors, four left-pointing lower actors,
95 uncovered floor cells. Bar hit counts and floor propagation are HOTR rules.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification/Campaign/Review283/C01_L013_Candidate.json"
# Reference tile symbols are mapped to HOTR's existing red=2, blue=5,
# green=1, yellow=4 palette. Rows are listed from top to bottom.
ROWS = (
    (4, 5, 2, 5, 1),
    (1, 1, 2, 2, 1),
    (4, 5, 4, 4, 2),
    (2, 5, 2, 1, 1),
    (5, 2, 5, 2, 5),
    (4, 1, 2, 5, 2),
    (2, 2, 5, 1, 1),
)

level = {
    "schemaVersion": 4,
    "revision": "HOTR Level 13 Emerald-floor local candidate R1",
    "id": "C01_L013",
    "chapter": 1,
    "levelInChapter": 13,
    "globalLevel": 13,
    "name": "Western Drain",
    "storyBeat": "Restore the hidden channel",
    "introductionTitle": "Open the crystal channels",
    "introductionInstruction": "Clear the crystal rods, then spread the rain seal across every floor cell.",
    "columns": 9,
    "rows": 11,
    "coordinateSystem": "bottom_left_y_up",
    "activeCells": [dict(x=x, y=y) for y in range(11) for x in range(9)],
    "initialTiles": [dict(x=x, y=10-row, color=color)
                     for row, colors in enumerate(ROWS) for x, color in enumerate(colors)],
    "obstacles": (
        [dict(x=x, y=4, family="emerald", hp=7, color=-1)
         for x in range(5, 9)]
        + [dict(x=7, y=y, family="emerald", hp=8, color=3, horizontal=True, reverse=True)
           for y in range(4)]
    ),
    "anchoredCrates": False,
    "activeColors": [1, 2, 4, 5],
    "tileSeed": 283013,
    "spawnPoints": [dict(x=x, y=10) for x in range(9)],
    "coveredFloorCells": [dict(x=8, y=y) for y in range(4)],
    "deliveryExits": [],
    "mossRegrowth": {"enabled": False},
    "movesProposal": 39,
    "goals": [dict(family="emerald", count=8), dict(family="floor", count=95)],
}
assert len(level["activeCells"]) == 99
assert len(level["initialTiles"]) == 35
assert len(level["obstacles"]) == 8
OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(OUT)
