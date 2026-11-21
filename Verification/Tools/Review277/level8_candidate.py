"""Generate an original HOTR Level 8 layout from observed obstacle counts.

The reference evidence establishes the board size, move count and two obstacle
bands, but not an unaided difficulty curve or exact refill sequence. Gem colors
are generated here with a stable seed; no reference artwork or tiles are copied.
"""

import json
import random
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / "Verification/Campaign/Review277/C01_L008_Candidate.json"
COLORS = (1, 2, 4, 5)


def has_match(cells):
    for (x, y), color in cells.items():
        if all(cells.get((x + dx, y)) == color for dx in (1, 2)):
            return True
        if all(cells.get((x, y + dy)) == color for dy in (1, 2)):
            return True
        if all(cells.get((x + dx, y + dy)) == color for dx, dy in ((1, 0), (0, 1), (1, 1))):
            return True
    return False


def has_legal_swap(cells):
    for (x, y), value in cells.items():
        for other in ((x + 1, y), (x, y + 1)):
            if other not in cells:
                continue
            cells[(x, y)], cells[other] = cells[other], value
            legal = has_match(cells)
            cells[(x, y)], cells[other] = value, cells[(x, y)]
            if legal:
                return True
    return False


def opening_gems():
    rng = random.Random(277008)
    for _ in range(1000):
        cells = {}
        for y in range(10):
            for x in range(6, 9):
                options = list(COLORS)
                rng.shuffle(options)
                for color in options:
                    cells[(x, y)] = color
                    if not has_match(cells):
                        break
                else:
                    cells.clear()
                    break
            if not cells:
                break
        if len(cells) == 30 and has_legal_swap(cells):
            return cells
    raise RuntimeError("No legal nonmatching opening found")


def main():
    gems = opening_gems()
    level = {
        "schemaVersion": 4,
        "revision": "HOTR Level 8 observed-band candidate R1",
        "id": "C01_L008",
        "chapter": 1,
        "levelInChapter": 8,
        "globalLevel": 8,
        "name": "Central Loading Bay",
        "storyBeat": "Arrival and clearing",
        "columns": 9,
        "rows": 10,
        "coordinateSystem": "bottom_left_y_up",
        "activeCells": [{"x": x, "y": y} for y in range(10) for x in range(9)],
        "initialTiles": [
            {"x": x, "y": y, "color": gems[(x, y)]}
            for y in range(10) for x in range(6, 9)
        ],
        "obstacles": [
            {"x": x, "y": y, "family": "crate", "hp": 2}
            for y in range(10) for x in range(2)
        ] + [
            {"x": x, "y": y, "family": "violet", "hp": 1}
            for y in range(10) for x in range(2, 6)
        ],
        "anchoredCrates": True,
        "activeColors": list(COLORS),
        "tileSeed": 277008,
        "spawnPoints": [{"x": x, "y": 9} for x in range(9)],
        "deliveryExits": [],
        "mossRegrowth": {"enabled": False},
        "movesProposal": 34,
        "goals": [
            {"family": "crate", "count": 20},
            {"family": "violet", "count": 40},
        ],
        "difficultyIntent": "Clear right-side violet rows to open access to the timber wall",
    }
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{OUTPUT}: 9x10, 20 two-hit crates, 40 violets, 30 original-color gems")


if __name__ == "__main__":
    main()
