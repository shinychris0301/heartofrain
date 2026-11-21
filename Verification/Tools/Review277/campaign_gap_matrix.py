"""Audit the 50 active HOTR levels against retained native opening observations.

This is a scope and provenance report, not an assertion of gameplay parity.
It intentionally leaves unknown mechanics unresolved instead of inventing them.
"""

import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
ACTIVE = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
NATIVE = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels"
OUTPUT = ROOT / "Verification/Evidence/Review277/ReferenceGapMatrix.json"


def row(number):
    source = ACTIVE / f"C01_L{number:03}.json"
    ours = json.loads(source.read_text(encoding="utf-8"))
    ours_goals = {g["family"]: g["count"] for g in ours.get("goals", [])}
    result = {
        "level": number,
        "active_source": source.relative_to(ROOT).as_posix(),
        "hotr": {
            "columns": ours["columns"],
            "rows": ours["rows"],
            "active_cells": len(ours["activeCells"]),
            "moves": ours["movesProposal"],
            "goals": ours_goals,
        },
        "reference_status": "not_supplied",
        "differences": [],
    }
    native = NATIVE / f"L{number:03}.json"
    if not native.exists():
        return result
    observed = json.loads(native.read_text(encoding="utf-8"))
    opening = observed.get("opening") or {}
    result["reference_status"] = observed.get("status", "unknown")
    result["reference_source"] = native.relative_to(ROOT).as_posix()
    result["reference"] = {
        "columns": opening.get("columns"),
        "rows": opening.get("rows"),
        "active_cells": opening.get("active_cells"),
        "moves": opening.get("moves"),
        "goals": opening.get("goals"),
        "starting_aids": observed.get("starting_aids"),
    }
    for key in ("columns", "rows", "active_cells", "moves"):
        native_value = result["reference"][key]
        if native_value is not None and native_value != result["hotr"][key]:
            result["differences"].append(key)
    # Native and HOTR names are not always the same mechanic. Goal dictionaries
    # are retained side by side; automated equivalence would overstate proof.
    return result


def main():
    rows = [row(n) for n in range(1, 51)]
    assert len(rows) == 50 and [r["level"] for r in rows] == list(range(1, 51))
    report = {
        "scope": "Opening board counts only. No equivalence claim for goals, effects, difficulty, assets, or exact moves.",
        "levels": rows,
        "summary": {
            "observed": sum(r["reference_status"] == "completed" for r in rows),
            "missing_reference": [r["level"] for r in rows if r["reference_status"] == "not_supplied"],
            "opening_size_or_move_differences": [r["level"] for r in rows if r["differences"]],
        },
    }
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report["summary"], indent=2))


if __name__ == "__main__":
    main()
