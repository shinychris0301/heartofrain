"""Build an original, gentler Chapter 1 campaign from the nine-column draft.

The reference study informs the *pacing*: one goal family for the first
encounters, a new mechanic in isolation, then combinations. No competitor
level layout, art, random generator or unreleased rule is copied here.
"""

from __future__ import annotations

import hashlib
import json
from collections import Counter
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Verification/Campaign/NineColumns228/Levels"
OUTPUT = ROOT / "Verification/Campaign/MatchAdaptation245/Levels"
MANIFEST = OUTPUT.parent / "Manifest.json"
SERVER_DRAFT = OUTPUT.parent / "ServerLevelCatalog.DRAFT.json"

# The prior solver's winning paths used 17,16,21,10,14,21,24,21,18,16,
# 30,8,25,13,24 actions for levels 1-15. These budgets leave a useful
# margin even before the one-mechanic opening changes are considered.
MOVES = (30, 30, 38, 30, 30, 36, 36, 40, 30, 30, 42, 30, 36, 40, 40)


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def tile_matches(tiles: dict[tuple[int, int], int], x: int, y: int, color: int) -> bool:
    def is_color(px: int, py: int) -> bool:
        return tiles.get((px, py)) == color

    for dx, dy in ((1, 0), (0, 1)):
        for offset in (-2, -1, 0):
            if all(
                (x + (offset + step) * dx, y + (offset + step) * dy) == (x, y)
                or is_color(x + (offset + step) * dx, y + (offset + step) * dy)
                for step in range(3)
            ):
                return True
    for dx in (-1, 1):
        for dy in (-1, 1):
            if all(is_color(x + ox, y + oy) for ox, oy in ((dx, 0), (0, dy), (dx, dy))):
                return True
    return False


def fill_vacated(level: dict, vacated: list[tuple[int, int]]) -> None:
    tiles = {(tile["x"], tile["y"]): tile["color"] for tile in level["initialTiles"]}
    colors = level["activeColors"]
    order = sorted(vacated, key=lambda cell: (cell[1], cell[0]))

    def assign(index: int) -> bool:
        if index == len(order):
            return True
        x, y = order[index]
        choices = sorted(
            colors,
            key=lambda color: sha(f'{level["globalLevel"]}:{x}:{y}:{color}'.encode()),
        )
        for color in choices:
            if tile_matches(tiles, x, y, color):
                continue
            tiles[(x, y)] = color
            if assign(index + 1):
                return True
            del tiles[(x, y)]
        return False

    if not assign(0):
        raise ValueError(f'No match-free fill for level {level["globalLevel"]}')
    level["initialTiles"] = [
        {"x": x, "y": y, "color": color}
        for (x, y), color in sorted(tiles.items(), key=lambda item: item[0])
    ]


def retune(level: dict) -> dict:
    number = level["globalLevel"]
    if number > 15:
        return level
    level["revision"] = "HOTR FTUE R1 / original mechanics, reference-informed pacing"
    level["movesProposal"] = MOVES[number - 1]
    vacated: list[tuple[int, int]] = []
    kept: list[dict] = []
    for obstacle in level["obstacles"]:
        family = obstacle["family"]
        if number <= 3 and family == "moss":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        elif number in (4, 5) and family == "crate":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        elif number == 7 and family == "crate":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        elif number == 8 and family == "moss":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        elif number == 9 and family == "crate":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        elif number == 11 and family == "stone":
            vacated.append((obstacle["x"], obstacle["y"]))
            continue
        kept.append(obstacle)
    if number == 3:
        # A small, visible two-hit introduction follows two single-hit levels.
        crates = [obstacle for obstacle in kept if obstacle["family"] == "crate"]
        for obstacle in sorted(crates, key=lambda o: (o["y"], o["x"]))[::3][:6]:
            obstacle["hp"] = 2
    level["obstacles"] = kept
    if vacated:
        fill_vacated(level, vacated)

    if number == 1:
        level["introducedFamilies"] = ["crate"]
    elif number == 4:
        level["introduces"] = "moss"
        level["introducedFamilies"] = ["moss"]

    counts = Counter(obstacle["family"] for obstacle in kept)
    if vacated:
        level["goals"] = [
            {**goal, "count": counts[goal["family"]]}
            for goal in level["goals"] if counts[goal["family"]] > 0
        ]
        level["targetTypeCount"] = len(counts)
        level["targetTypeLimit"] = len(counts)
        level["familiesPresent"] = [family for family in level["familiesPresent"] if family in counts]
        kept_cells = {(obstacle["x"], obstacle["y"]) for obstacle in kept}
        level["formations"] = [
            {**formation, "cells": cells}
            for formation in level["formations"]
            if (cells := [cell for cell in formation["cells"] if (cell["x"], cell["y"]) in kept_cells])
        ]
        level["objectivePolicy"] = (
            "First encounters isolate one family; later encounters combine known families. "
            "Goals count collectible owners, not damage hits."
        )
    metrics = level.get("metrics", {})
    metrics.update({
        "activeCells": len(level["activeCells"]),
        "bodyCells": len(kept),
        "occupiedObstacleCells": len(kept),
        "coveragePercent": round(100 * len(kept) / len(level["activeCells"]), 1),
        "targetTypes": len(counts),
        "damageUnits": sum(max(0, obstacle["hp"]) for obstacle in kept),
        "minimumDamageUnitsPerMove": round(
            sum(max(0, obstacle["hp"]) for obstacle in kept) / level["movesProposal"], 2
        ),
        "counts": dict(counts),
    })
    level["metrics"] = metrics
    if vacated or number == 3:
        level["validation"] = {
            "noInitialMatches": True,
            "fullSolvability": "PENDING_NATIVE_MODEL",
            "difficultyParity": "NOT_VERIFIED_BY_HUMAN_PLAYTEST",
        }
    return level


def validate_shape(level: dict) -> None:
    active = {(cell["x"], cell["y"]) for cell in level["activeCells"]}
    tiles = {(cell["x"], cell["y"]): cell["color"] for cell in level["initialTiles"]}
    obstacles = {(cell["x"], cell["y"]) for cell in level["obstacles"]}
    assert level["columns"] == 9 and 9 <= level["rows"] <= 11
    assert len(active) == len(level["activeCells"])
    assert not (tiles.keys() & obstacles)
    assert set(tiles) | obstacles == active
    assert len(tiles) + len(obstacles) == len(active)
    assert all(not tile_matches(tiles, x, y, color) for (x, y), color in tiles.items())
    counts = Counter(obstacle["family"] for obstacle in level["obstacles"])
    assert {g["family"]: g["count"] for g in level["goals"]} == counts
    assert 1 <= len(counts) <= 4


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    manifest = {"source": str(SOURCE.relative_to(ROOT)).replace('\\', '/'), "levels": []}
    server = json.loads((ROOT / "Backend/config/levels.json").read_text(encoding='utf-8-sig'))
    server["version"] = "DRAFT-match-adaptation-245-NOT-ACTIVE"
    server["scope"] = "Staged campaign metadata only. Do not deploy before versioned attempt cutover."
    for number in range(1, 51):
        name = f"C01_L{number:03d}.json"
        source = SOURCE / name
        original = source.read_bytes()
        level = retune(json.loads(original.decode('utf-8-sig')))
        if number <= 15:
            validate_shape(level)
            payload = (json.dumps(level, ensure_ascii=False, indent=2) + '\n').encode('utf-8')
        else:
            payload = original
        (OUTPUT / name).write_bytes(payload)
        digest = sha(payload)
        manifest["levels"].append({
            "level": number,
            "levelSHA256": digest,
            "changed": payload != original,
            "moves": level["movesProposal"],
            "goals": level["goals"],
        })
        entry = server["levels"][number - 1]
        assert entry["level"] == number
        entry["source"] = f"Verification/Campaign/MatchAdaptation245/Levels/{name}"
        entry["sourceSHA256"] = digest
        entry["configHash"] = digest
        entry["moves"] = level["movesProposal"]
        entry["tileSeed"] = level["tileSeed"]
        entry["goals"] = level["goals"]
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    SERVER_DRAFT.write_text(json.dumps(server, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f'Built {len(manifest["levels"])} original HOTR levels; 15 early levels retuned.')


if __name__ == "__main__":
    main()
