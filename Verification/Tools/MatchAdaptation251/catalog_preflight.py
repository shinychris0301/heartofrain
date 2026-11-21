"""Create and validate the inactive Level 3 server-catalog draft.

No database, hosted service or replay worker is contacted or modified.
"""

from __future__ import annotations

import copy
import hashlib
import json
from pathlib import Path
import sys


ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.wallet_schemas import LevelCatalog  # noqa: E402

BASE = ROOT / "Verification/Campaign/MatchAdaptation249/ServerLevelCatalog.DRAFT.json"
OUTPUT = ROOT / "Verification/Campaign/MatchAdaptation251/ServerLevelCatalog.DRAFT.json"
OLD = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels251/C01_L003.json"
NEW = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json"


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main() -> None:
    base = json.loads(BASE.read_text(encoding="utf-8"))
    draft = copy.deepcopy(base)
    assert len(draft["levels"]) == 50
    before = base["levels"][2]
    assert before["level"] == 3 and before["sourceSHA256"] == sha(OLD)
    level = json.loads(NEW.read_text(encoding="utf-8"))
    after = draft["levels"][2]
    after["source"] = "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json"
    after["sourceSHA256"] = after["configHash"] = sha(NEW)
    after["moves"] = level["movesProposal"]
    after["goals"] = level["goals"]
    assert after["tileSeed"] == level["tileSeed"] and after["reward"] == before["reward"]
    assert after["moves"] == 30 and after["goals"][0]["count"] == 40
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(draft, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    old_model = LevelCatalog.model_validate(base)
    new_model = LevelCatalog.model_validate_json(OUTPUT.read_bytes())
    assert len(new_model.levels) == len(old_model.levels) == 50
    for old_row, new_row in zip(old_model.levels, new_model.levels, strict=True):
        if old_row.level != 3:
            assert old_row == new_row, old_row.level
    print(json.dumps({
        "status": "static_catalog_preflight_pass",
        "changedLevels": [3],
        "priorLevel3SHA256": sha(OLD),
        "observedLevel3SHA256": sha(NEW),
        "candidateCatalogSHA256": sha(OUTPUT),
        "liveDatabaseChecked": False,
        "replayWorkerChecked": False,
        "catalogActivated": False,
    }))


if __name__ == "__main__":
    main()
