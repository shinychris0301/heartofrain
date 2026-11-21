"""Prepare the observed Level 3 opening and retain the prior attempt source.

This is a local authoring tool. It does not modify a hosted catalog or player data.
The rows below are transcribed from the reviewed Match Villains L003 opening;
``#`` denotes a crate. The visible reinforced lower group is modeled as HP2.
"""

from __future__ import annotations

import copy
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
LEVEL = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json"
ARCHIVE = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels251"
ORIGINAL_MANIFEST = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/Graphics.json"
OLD_SHA256 = "26e87f4e6bdca08a840d471090bff02e9a603f00e8238003b484f7e458c31f5c"
ROWS = (
    "####G####",
    "###YGR###",
    "##RGBGG##",
    "#BYBGBRY#",
    "BRGRYRBYG",
    "#YBRBYGR#",
    "##GYGBR##",
    "###YRY###",
    "####B####",
)
COLOR = {"G": 1, "R": 2, "Y": 4, "B": 5}


def build(source: dict) -> dict:
    level = copy.deepcopy(source)
    assert level["id"] == "C01_L003" and all(len(row) == 9 for row in ROWS)
    level["revision"] = "HOTR observed Level 3 opening R1 / original mechanics"
    level["activeCells"] = [{"x": x, "y": y} for x in range(9) for y in range(9)]
    level["initialTiles"] = []
    level["obstacles"] = []
    for x in range(9):
        for y in range(9):
            symbol = ROWS[8 - y][x]
            if symbol != "#":
                level["initialTiles"].append({"x": x, "y": y, "color": COLOR[symbol]})
            else:
                hp = 1 if y >= 5 else 2
                level["obstacles"].append({
                    "instanceId": f"C01_L003_crate_{x}_{y}",
                    "family": "crate", "layer": "body", "hp": hp,
                    "x": x, "y": y,
                    "art": f"OB_CRATE_HP{hp}", "motion": "falls",
                })
    assert len(level["initialTiles"]) == 41 and len(level["obstacles"]) == 40
    assert sum(p["hp"] == 1 for p in level["obstacles"]) == 20
    assert sum(p["hp"] == 2 for p in level["obstacles"]) == 20
    level["spawnPoints"] = [{"x": x, "y": 8} for x in range(9)]
    level["obstaclePlacement"] = "observed plain upper and reinforced lower crate banks"
    level["movesProposal"] = 30
    level["goals"] = [{"type": "clear_obstacle", "family": "crate", "count": 40}]
    level["formations"] = [{
        "layer": "body",
        "cells": [{"x": p["x"], "y": p["y"]} for p in level["obstacles"]],
    }]
    level["metrics"].update({
        "activeCells": 81, "bodyCells": 40, "occupiedObstacleCells": 40,
        "coveragePercent": 49.4, "coverageCapPercent": 50,
        "damageUnits": 60, "minimumDamageUnitsPerMove": 2,
        "counts": {"crate": 40},
    })
    level["validation"]["fullSolvability"] = "PENDING_NATIVE_MODEL"
    level["validation"]["difficultyParity"] = "NOT_VERIFIED_BY_HUMAN_PLAYTEST"
    return level


def main() -> None:
    original = LEVEL.read_bytes()
    assert hashlib.sha256(original).hexdigest() == OLD_SHA256, "Unexpected active Level 3 source"
    assert not ARCHIVE.exists(), "Review251 archive already exists"
    old = json.loads(original)
    new = build(old)
    entry = copy.deepcopy(json.loads(ORIGINAL_MANIFEST.read_text(encoding="utf-8"))["entries"][2])
    assert entry["level"] == 3 and entry["width"] == entry["height"] == 606
    entry["config"] = OLD_SHA256
    ARCHIVE.mkdir(parents=True)
    (ARCHIVE / "C01_L003.json").write_bytes(original)
    (ARCHIVE / "Graphics.json").write_text(
        json.dumps({"entries": [entry]}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    LEVEL.write_text(json.dumps(new, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({
        "oldSHA256": OLD_SHA256,
        "newSHA256": hashlib.sha256(LEVEL.read_bytes()).hexdigest(),
        "cells": len(new["activeCells"]),
        "gems": len(new["initialTiles"]),
        "crates": len(new["obstacles"]),
        "damageUnits": sum(p["hp"] for p in new["obstacles"]),
    }))


if __name__ == "__main__":
    main()
