"""Create the local Emerald-column candidate from the retained Level 11 opening.

Only geometry, move budget and target count are observed in the reference.
Tile colors and the per-hit column rule are HOTR proposals to test.
"""
import json
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification/Campaign/Review281/C01_L011_Candidate.json"
RNG = random.Random(281011)
COLORS = (1, 2, 4, 5)


def active(x, y):
    return y > 0 or 2 <= x <= 6


def no_match(placed, x, y, color):
    return not (
        placed.get((x - 1, y)) == placed.get((x - 2, y)) == color
        or placed.get((x, y + 1)) == placed.get((x, y + 2)) == color
        or (placed.get((x - 1, y)) == color
            and placed.get((x, y + 1)) == color
            and placed.get((x - 1, y + 1)) == color)
    )


placed = {}
for y in range(9, 0, -1):
    for x in (0, 1, 7, 8):
        choices = list(COLORS)
        RNG.shuffle(choices)
        placed[(x, y)] = next(c for c in choices if no_match(placed, x, y, c))

level = {
    "schemaVersion": 4,
    "revision": "HOTR Level 11 Emerald local candidate R1",
    "id": "C01_L011",
    "chapter": 1,
    "levelInChapter": 11,
    "globalLevel": 11,
    "name": "First Stone Bank",
    "storyBeat": "Remove broken masonry",
    "introductionTitle": "Clear the emerald columns",
    "introductionInstruction": "Matches beside a column and power-ups remove its sections. Clear all five columns.",
    "columns": 9,
    "rows": 10,
    "coordinateSystem": "bottom_left_y_up",
    "activeCells": [dict(x=x, y=y) for y in range(10) for x in range(9) if active(x, y)],
    "initialTiles": [dict(x=x, y=y, color=placed[(x, y)])
                     for y in range(1, 10) for x in (0, 1, 7, 8)],
    "obstacles": [dict(x=x, y=0, family="emerald", hp=10, color=-1)
                  for x in range(2, 7)],
    "activeColors": list(COLORS),
    "tileSeed": 281011,
    "spawnPoints": [dict(x=x, y=9) for x in range(9)],
    "coveredFloorCells": [],
    "deliveryExits": [],
    "mossRegrowth": {"enabled": False},
    "movesProposal": 30,
    "goals": [dict(family="emerald", count=5)],
}
assert len(level["activeCells"]) == 86
assert len(level["initialTiles"]) == 36
OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(OUT)
