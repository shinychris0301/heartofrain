"""Pin current Unity campaign metadata into a review-only backend catalog.

This never changes Backend/config/levels.json or approves a replay worker.
"""

from __future__ import annotations

import copy
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
ACTIVE = ROOT / "Backend/config/levels.json"
OUTPUT = ROOT / "Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json"
REPORT = ROOT / "Verification/Evidence/Review269/CatalogPreflight.json"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"


def prepare(root: Path = ROOT) -> tuple[dict, dict]:
    active_path = root / ACTIVE.relative_to(ROOT)
    active_raw = active_path.read_bytes()
    active = json.loads(active_raw)
    if [row["level"] for row in active["levels"]] != list(range(1, 51)):
        raise ValueError("active catalog level order changed")
    draft = copy.deepcopy(active)
    draft["version"] = "DRAFT-current-campaign-269-NOT-ACTIVE"
    draft["scope"] = ("Review-only metadata from current Unity levels. No hosted catalog, "
                      "replay worker or attempt-history migration is activated.")
    changed: list[int] = []
    for row in draft["levels"]:
        number = row["level"]
        relative = Path(f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{number:03}.json")
        if row["source"] != relative.as_posix():
            raise ValueError(f"L{number}: unexpected source path")
        raw = (root / relative).read_bytes()
        level = json.loads(raw.decode("utf-8-sig"))
        columns, rows = level.get("columns"), level.get("rows")
        if (level.get("id") != f"C01_L{number:03}" or level.get("globalLevel") != number
                or type(columns) is not int or not 3 <= columns <= 15
                or type(rows) is not int or not 3 <= rows <= 15):
            raise ValueError(f"L{number}: invalid identity or geometry")
        cells = {(cell["x"], cell["y"]) for cell in level["activeCells"]}
        if not cells or len(cells) != len(level["activeCells"]) or any(
                type(x) is not int or type(y) is not int
                or not 0 <= x < columns or not 0 <= y < rows for x, y in cells):
            raise ValueError(f"L{number}: invalid active cells")
        goals = level["goals"]
        if (not goals or len({goal["family"] for goal in goals}) != len(goals)
                or any(goal["count"] < 1 for goal in goals)
                or not 1 <= level["movesProposal"] <= 1000
                or not 1 <= level["tileSeed"] <= 4_294_967_295):
            raise ValueError(f"L{number}: invalid goals, moves or seed")
        floor = [goal for goal in goals if goal["family"] == "floor"]
        covered = level.get("coveredFloorCells", [])
        if bool(floor) != bool(covered) or (floor and floor[0]["count"] != len(cells) - len(covered)):
            raise ValueError(f"L{number}: covered floor goal mismatch")
        digest = hashlib.sha256(raw).hexdigest()
        if digest != row["sourceSHA256"]:
            changed.append(number)
        row.update(sourceSHA256=digest, configHash=digest,
                   moves=level["movesProposal"], tileSeed=level["tileSeed"], goals=goals)
    report = {
        "status": "PASS_DRAFT_CATALOG_PREFLIGHT",
        "activeCatalogSHA256": hashlib.sha256(active_raw).hexdigest(),
        "changedLevels": changed,
        "levels": 50,
        "level6": {key: draft["levels"][5][key] for key in
                   ("sourceSHA256", "configHash", "moves", "tileSeed", "goals")},
        "hostedCatalogChanged": False,
        "replayWorkerVerified": False,
        "historyMigrationReady": False,
    }
    return draft, report


def main() -> None:
    draft, report = prepare()
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(draft, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    report["draftSHA256"] = hashlib.sha256(OUTPUT.read_bytes()).hexdigest()
    REPORT.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(report, ensure_ascii=False))


if __name__ == "__main__":
    main()
