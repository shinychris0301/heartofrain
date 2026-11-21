"""Author a local Level 12 opening from the retained native observation.

The 9x10 mask, 26 crates, four lower horizontal actors and 30 moves are
observed. Seven-cell retraction, tile colors and anchored crates are HOTR
adaptations pending a complete isolated rule study.
"""
import json
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification/Campaign/Review282/C01_L012_Candidate.json"
COLORS = (1, 2, 4, 5)
CRATES = {
    9: (3, 4, 5),
    8: (2, 3, 5, 6),
    7: (1, 2, 6, 7),
    6: (0, 1, 7, 8),
    5: (0, 8),
    4: tuple(range(9)),
}


def active(x, y):
    return y >= 4 or 1 <= x <= 7


def gem(x, y):
    return y >= 4 and x not in CRATES.get(y, ())


def no_match(placed, x, y, color):
    return not (
        placed.get((x - 1, y)) == placed.get((x - 2, y)) == color
        or placed.get((x, y + 1)) == placed.get((x, y + 2)) == color
        or (placed.get((x - 1, y)) == color
            and placed.get((x, y + 1)) == color
            and placed.get((x - 1, y + 1)) == color)
    )


rng = random.Random(282012)
placed = {}
for y in range(9, 3, -1):
    for x in range(9):
        if not gem(x, y):
            continue
        choices = list(COLORS)
        rng.shuffle(choices)
        placed[(x, y)] = next(c for c in choices if no_match(placed, x, y, c))

level = {
    "schemaVersion": 4,
    "revision": "HOTR Level 12 Emerald-bar local candidate R1",
    "id": "C01_L012",
    "chapter": 1,
    "levelInChapter": 12,
    "globalLevel": 12,
    "name": "The Fallen Arch",
    "storyBeat": "Open the blocked approach",
    "introductionTitle": "Clear the Emerald bars",
    "introductionInstruction": "Break the upper crates and make matches beside the bars. Their crystal tips retreat to the left.",
    "columns": 9,
    "rows": 10,
    "coordinateSystem": "bottom_left_y_up",
    "activeCells": [dict(x=x, y=y) for y in range(10) for x in range(9) if active(x, y)],
    "initialTiles": [dict(x=x, y=y, color=placed[(x, y)])
                     for y in range(9, 3, -1) for x in range(9) if gem(x, y)],
    "obstacles": (
        [dict(x=x, y=y, family="crate", hp=1, color=-1)
         for y in range(9, 3, -1) for x in CRATES[y]]
        + [dict(x=1, y=y, family="emerald", hp=7, color=-1, horizontal=True)
           for y in range(4)]
    ),
    "anchoredCrates": True,
    "activeColors": list(COLORS),
    "tileSeed": 282012,
    "spawnPoints": [dict(x=x, y=9) for x in range(9)],
    "coveredFloorCells": [],
    "deliveryExits": [],
    "mossRegrowth": {"enabled": False},
    "movesProposal": 30,
    "goals": [dict(family="emerald", count=4), dict(family="crate", count=26)],
}
assert len(level["activeCells"]) == 82
assert len(level["initialTiles"]) == 28
assert len(level["obstacles"]) == 30
OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(OUT)
