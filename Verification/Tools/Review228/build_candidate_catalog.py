"""Build a non-active server catalog for the staged nine-column campaign.

This does not alter Backend/config/levels.json or any deployed authority.
"""

import argparse
import copy
import hashlib
import json
from pathlib import Path


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path.cwd())
    args = parser.parse_args()
    root = args.root.resolve()
    candidate = root / "Verification/Campaign/NineColumns228"
    current = json.loads((root / "Backend/config/levels.json").read_text(encoding="utf-8"))
    result = copy.deepcopy(current)
    result["version"] = "DRAFT-nine-columns-228-NOT-ACTIVE"
    result["scope"] = "Staged metadata only. Not an approved replay worker or deployment catalog."
    if len(result["levels"]) != 50:
        raise ValueError("Expected 50 existing catalog entries")
    for entry in result["levels"]:
        number = entry["level"]
        path = candidate / "Levels" / f"C01_L{number:03}.json"
        raw = path.read_bytes()
        data = json.loads(raw.decode("utf-8-sig"))
        if data["globalLevel"] != number or data["columns"] != 9 or not 9 <= data["rows"] <= 11:
            raise ValueError(f"L{number}: dimension or level mismatch")
        before_types = {goal["family"]: goal["type"] for goal in entry["goals"]}
        if set(before_types) != {goal["family"] for goal in data["goals"]}:
            raise ValueError(f"L{number}: goal family mismatch")
        if data["movesProposal"] != entry["moves"] or data["tileSeed"] != entry["tileSeed"]:
            raise ValueError(f"L{number}: move budget or tile seed changed")
        digest = hashlib.sha256(raw).hexdigest()
        entry["source"] = path.relative_to(root).as_posix()
        entry["sourceSHA256"] = digest
        entry["configHash"] = digest
        entry["goals"] = [dict(type=before_types[goal["family"]],
                               family=goal["family"], count=goal["count"])
                          for goal in data["goals"]]
    output = candidate / "ServerLevelCatalog.DRAFT.json"
    output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps({"status": "STAGED_NOT_ACTIVE", "levels": len(result["levels"]),
                      "sha256": hashlib.sha256(output.read_bytes()).hexdigest()}))


if __name__ == "__main__":
    main()
