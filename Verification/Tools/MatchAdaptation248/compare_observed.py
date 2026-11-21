"""Compare recorded Match Villains openings with HOTR's authored levels.

This is a descriptive audit. It does not equate unlike obstacle families or
infer hidden refill, hint, health, or level-generation rules from screenshots.
"""

from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OBSERVED = ROOT / "Verification/Evidence/MatchVillains237/ObservedLevels.json"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
OUT = ROOT / "Verification/Evidence/Review248/ObservedComparison.json"


def compare() -> dict:
    recorded = json.loads(OBSERVED.read_text(encoding="utf-8"))["levels"]
    rows = []
    for item in recorded:
        number = item["level"]
        opening = item.get("opening") or {}
        grid = opening.get("grid") or {}
        current = json.loads((LEVELS / f"C01_L{number:03d}.json").read_text(encoding="utf-8-sig"))
        reference_rows, reference_columns = grid.get("rows"), grid.get("columns")
        reference_moves = opening.get("moves")
        rows.append({
            "level": number,
            "referenceStatus": item.get("status"),
            "referenceRows": reference_rows,
            "referenceColumns": reference_columns,
            "referenceMoves": reference_moves,
            "referenceGoal": opening.get("goal", opening.get("goals")),
            "referenceShape": grid.get("shape"),
            "hotrRows": current["rows"],
            "hotrColumns": current["columns"],
            "hotrMoves": current["movesProposal"],
            "hotrGoals": current["goals"],
            "hotrObstacleCount": len(current.get("obstacles") or []),
            "geometryMatches": reference_rows == current["rows"] and reference_columns == current["columns"],
            "moveBudgetMatches": reference_moves == current["movesProposal"],
            "conflictsWithApprovedNineColumnNineToElevenRowRule": (
                isinstance(reference_columns, int) and reference_columns != 9
            ) or (isinstance(reference_rows, int) and not 9 <= reference_rows <= 11),
        })
    return {
        "scope": "Recorded player-visible reference openings only; no claim of internal rule identity.",
        "observedLevels": len(rows),
        "completedReferenceLevels": [row["level"] for row in rows if row["referenceStatus"] == "completed"],
        "unobservedHotrLevels": [number for number in range(1, 51) if number not in {row["level"] for row in rows}],
        "geometryMatchingLevels": [row["level"] for row in rows if row["geometryMatches"]],
        "moveBudgetMatchingLevels": [row["level"] for row in rows if row["moveBudgetMatches"]],
        "approvedGeometryConflicts": [row["level"] for row in rows if row["conflictsWithApprovedNineColumnNineToElevenRowRule"]],
        "levels": rows,
    }


if __name__ == "__main__":
    result = compare()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: result[key] for key in (
        "observedLevels", "geometryMatchingLevels", "moveBudgetMatchingLevels", "approvedGeometryConflicts"
    )}))
