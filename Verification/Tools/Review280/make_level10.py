"""Build the locally proposed Level 10 Safe opening from retained geometry.

The reference establishes the 9x10/86/28/25-coin opening and a 5x5 Safe.
The exact gem placement and second color quota remain local proposals.
"""
import json
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification/Campaign/Review280/C01_L010_Candidate.json"
RNG = random.Random(280010)
COLORS = (1, 2, 4, 5)  # green, red, gold, water


def active(x, y):
    return y > 0 or 2 <= x <= 6


def safe(x, y):
    return 2 <= x <= 6 and 0 <= y <= 4


def no_opening_match(placed, x, y, color):
    if placed.get((x - 1, y)) == placed.get((x - 2, y)) == color:
        return False
    if placed.get((x, y + 1)) == placed.get((x, y + 2)) == color:
        return False
    # The live matcher also recognizes a two-by-two square.
    if (placed.get((x - 1, y)) == color
            and placed.get((x, y + 1)) == color
            and placed.get((x - 1, y + 1)) == color):
        return False
    return True


def make_tiles():
    placed = {}
    for y in range(9, -1, -1):
        for x in range(9):
            if not active(x, y) or safe(x, y):
                continue
            choices = list(COLORS)
            RNG.shuffle(choices)
            for color in choices:
                if no_opening_match(placed, x, y, color):
                    placed[(x, y)] = color
                    break
            else:
                raise AssertionError(f"No legal tile at {(x, y)}")
    return [dict(x=x, y=y, color=color)
            for (x, y), color in sorted(placed.items(), key=lambda item: (item[0][1], item[0][0]))]


level = {
    "schemaVersion": 4,
    "revision": "HOTR Level 10 Safe/coin local candidate R1",
    "id": "C01_L010",
    "chapter": 1,
    "levelInChapter": 10,
    "globalLevel": 10,
    "name": "Timber Basin",
    "storyBeat": "Arrival and clearing",
    "introductionTitle": "Open the rain vault",
    "introductionInstruction": "Match red, then green tiles to reveal the coins. Match beside the coins or use power-ups to collect them.",
    "columns": 9,
    "rows": 10,
    "coordinateSystem": "bottom_left_y_up",
    "activeCells": [dict(x=x, y=y) for y in range(10) for x in range(9) if active(x, y)],
    "initialTiles": make_tiles(),
    "obstacles": [dict(x=2, y=0, family="safe", hp=20, color=2)],
    "activeColors": list(COLORS),
    "tileSeed": 280010,
    "spawnPoints": [dict(x=x, y=9) for x in range(9)],
    "coveredFloorCells": [],
    "deliveryExits": [],
    "mossRegrowth": {"enabled": False},
    "movesProposal": 28,
    "goals": [dict(family="coin", count=25)],
}

assert len(level["activeCells"]) == 86
assert len(level["initialTiles"]) == 61
OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(OUT)
