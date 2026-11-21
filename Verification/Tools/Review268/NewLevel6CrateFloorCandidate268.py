"""Author an isolated Heart of the Rain Level 6 candidate on the E: drive.

The layout is informed by observed counts and the empty lower rows. Gem colors
are generated here, rather than copied from the reference game's board.
"""

import json
import random
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L006_FloorCandidate_R1.json"
COLORS = (1, 2, 4, 5)
GREEN, RED, BLUE = 2, 4, 1
FORCED = {
    (0, 6): BLUE,
    (1, 6): GREEN,
    (2, 6): GREEN,
    (3, 6): RED,
    (4, 6): GREEN,
    (5, 6): BLUE,
    (3, 7): GREEN,
}


def colors():
    rng = random.Random(268)
    cells = {}
    for y in range(6, 10):
        for x in range(9):
            candidates = [FORCED[(x, y)]] if (x, y) in FORCED else list(COLORS)
            if (x, y) not in FORCED:
                rng.shuffle(candidates)
            for color in candidates:
                if x >= 2 and cells.get((x - 1, y)) == cells.get((x - 2, y)) == color:
                    continue
                if y >= 8 and cells.get((x, y - 1)) == cells.get((x, y - 2)) == color:
                    continue
                if x >= 1 and y >= 7 and all(
                    cells.get(point) == color
                    for point in ((x - 1, y), (x - 1, y - 1), (x, y - 1))
                ):
                    continue
                cells[(x, y)] = color
                break
            else:
                raise ValueError(f"Cannot place a nonmatching gem at {x},{y}")
    return cells


def main():
    cells = colors()
    level = {
        "schemaVersion": 4,
        "revision": "HOTR L6 isolated stationary-crate floor candidate R1",
        "id": "C01_L006",
        "chapter": 1,
        "levelInChapter": 6,
        "globalLevel": 6,
        "name": "Timber Waist",
        "storyBeat": "Arrival and clearing",
        "columns": 9,
        "rows": 10,
        "coordinateSystem": "bottom_left_y_up",
        "activeCells": [{"x": x, "y": y} for x in range(9) for y in range(10)],
        "coveredFloorCells": [{"x": x, "y": y} for x in range(9) for y in range(2)],
        "initialTiles": [
            {"x": x, "y": y, "color": cells[(x, y)]}
            for x in range(9) for y in range(6, 10)
        ],
        "obstacles": [
            {"instanceId": f"C01_L006_crate_{x}_{y}", "family": "crate", "layer": "body",
             "hp": 2, "x": x, "y": y, "art": "OB_CRATE_HP2", "motion": "anchored"}
            for x in range(9) for y in range(2, 6)
        ],
        "anchoredCrates": True,
        "activeColors": list(COLORS),
        "tileSeed": 268,
        "spawnPoints": [{"x": x, "y": 9} for x in range(9)],
        "deliveryExits": [],
        "mossRegrowth": {"enabled": False},
        "movesProposal": 36,
        "difficultyIntent": "Early crate layers and covered-floor expansion with a guided four-match",
        "goals": [
            {"type": "clear_obstacle", "family": "crate", "count": 36},
            {"type": "cover_floor", "family": "floor", "count": 72},
        ],
        "lesson": {
            "id": "C01_L006_crate_floor",
            "text": "Clear crates to open the lower rows, then spread the rain seal across the board.",
            "guidedSwap": {"from": {"x": 3, "y": 7}, "to": {"x": 3, "y": 6}},
        },
    }
    OUTPUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{OUTPUT}: {len(level['activeCells'])} active, {len(level['initialTiles'])} gems, "
          f"{len(level['obstacles'])} anchored crates, {len(level['coveredFloorCells'])} covered empty cells")


if __name__ == "__main__":
    main()
