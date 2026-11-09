"""Stage a fixed-nine-column campaign without changing active app or server data.

Already compliant levels keep their exact bytes. Wider levels use the Review117
9x9 rebalancing draft, then move fixed blockers to refill-safe segment bottoms.
The result still requires model, balance, art and migration acceptance.
"""

import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Review117"))
from fix_all_gap_drafts import adjust  # noqa: E402


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path.cwd())
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    root, output = args.root.resolve(), args.output.resolve()
    allowed = (root / ".verification-cache").resolve()
    if not output.is_relative_to(allowed) or output.exists():
        raise ValueError("Use a new output directory inside .verification-cache")
    source = root / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
    drafts = root / ".verification-cache/Review228/NineColumnDrafts"
    output.mkdir(parents=True)
    records = []
    for number in range(1, 51):
        name = f"C01_L{number:03}.json"
        before = (source / name).read_bytes()
        original = json.loads(before.decode("utf-8-sig"))
        if original["columns"] == 9:
            after = before
        else:
            candidate = json.loads((drafts / name).read_text(encoding="utf-8"))
            candidate, changes = adjust(candidate)
            if number in (27, 44) and candidate.get("mossRegrowth", {}).get("enabled"):
                candidate["mossRegrowth"]["safeSegmentBottom"] = True
            candidate["revision"] = "DRAFT Review228 nine-column layout; not approved for release"
            candidate["validation"] = {"status": "DRAFT_NOT_VALIDATED"}
            after = (json.dumps(candidate, indent=2) + "\n").encode("utf-8")
        selected = json.loads(after.decode("utf-8-sig"))
        if selected["columns"] != 9 or selected["rows"] not in (9, 10, 11):
            raise ValueError(f"L{number}: wrong dimensions")
        if {g["family"] for g in selected["goals"]} != {g["family"] for g in original["goals"]}:
            raise ValueError(f"L{number}: goal family changed")
        (output / name).write_bytes(after)
        records.append({"level": number, "columns": selected["columns"], "rows": selected["rows"],
                        "changed": after != before, "sha256": hashlib.sha256(after).hexdigest(),
                        "goalUnitsBefore": sum(g["count"] for g in original["goals"]),
                        "goalUnitsAfter": sum(g["count"] for g in selected["goals"])})
    result = {"scope": "Staged level JSON only; no Unity model, Android, visual art, server or migration acceptance.",
              "levels": records}
    (output / "Report.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"levels": len(records), "changed": sum(r["changed"] for r in records),
                      "dimensions": sorted({(r["columns"], r["rows"]) for r in records})}))


if __name__ == "__main__":
    main()
