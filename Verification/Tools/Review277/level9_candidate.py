"""Generate an isolated HOTR Level 9 Violet/rain-seal board candidate."""

import json
import random
from pathlib import Path

from level8_candidate import has_legal_swap, has_match


ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / "Verification/Campaign/Review277/C01_L009_Candidate.json"
COLORS = (0, 1, 2, 4, 5)


def opening_gems():
    rng = random.Random(277009)
    for _ in range(1000):
        gems = {}
        for y in range(4, 7):
            for x in range(3, 6):
                choices = list(COLORS)
                rng.shuffle(choices)
                for color in choices:
                    gems[(x, y)] = color
                    if not has_match(gems):
                        break
                else:
                    gems.clear()
                    break
            if not gems:
                break
        if len(gems) == 9 and has_legal_swap(gems):
            return gems
    raise RuntimeError("No playable nonmatching central opening")


def main():
    gems = opening_gems()
    rows = [range(2, 7), range(1, 8)] + [range(9) for _ in range(7)] + [range(1, 8), range(2, 7)]
    active = [(x, y) for y, xs in enumerate(rows) for x in xs]
    assert len(active) == 87
    level = {
        "schemaVersion": 4,
        "revision": "HOTR Level 9 violet/rain-seal candidate R1",
        "id": "C01_L009",
        "chapter": 1,
        "levelInChapter": 9,
        "globalLevel": 9,
        "name": "Two Landings",
        "storyBeat": "Arrival and clearing",
        "columns": 9,
        "rows": 11,
        "coordinateSystem": "bottom_left_y_up",
        "activeCells": [{"x": x, "y": y} for x, y in active],
        "coveredFloorCells": [{"x": 4, "y": 5}],
        "initialTiles": [{"x": x, "y": y, "color": gems[(x, y)]} for y in range(4, 7) for x in range(3, 6)],
        "obstacles": [
            {"x": x, "y": y, "family": "violet", "hp": 1}
            for x, y in active if (x, y) not in gems
        ],
        "activeColors": list(COLORS),
        "tileSeed": 277009,
        # As on the accepted Violet Level 7, each newly exposed segment can
        # refill from above its local blocker boundary.
        "spawnPoints": [{"x": x, "y": y} for x, y in active],
        "deliveryExits": [],
        "mossRegrowth": {"enabled": False},
        "movesProposal": 26,
        "goals": [{"family": "violet", "count": 78}, {"family": "floor", "count": 86}],
    }
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(level, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{OUTPUT}: 87 cells, 78 violets, 86 rain-seal goals, nine center gems")


if __name__ == "__main__":
    main()
