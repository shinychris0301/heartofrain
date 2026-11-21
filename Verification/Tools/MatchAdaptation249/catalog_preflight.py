"""Read-only validation of the observed Level 2 draft catalog.

This never accesses or modifies the hosted database or replay worker.
"""

from __future__ import annotations

import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.wallet_schemas import LevelCatalog  # noqa: E402


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check() -> dict:
    base_path = ROOT / "Verification/Campaign/MatchAdaptation248/ServerLevelCatalog.DRAFT.json"
    draft_path = ROOT / "Verification/Campaign/MatchAdaptation249/ServerLevelCatalog.DRAFT.json"
    old_path = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels249/C01_L002.json"
    new_path = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L002.json"
    base = LevelCatalog.model_validate_json(base_path.read_bytes())
    draft = LevelCatalog.model_validate_json(draft_path.read_bytes())
    assert len(base.levels) == len(draft.levels) == 50
    assert base.levels[1].sourceSHA256 == base.levels[1].configHash == digest(old_path)
    assert draft.levels[1].sourceSHA256 == draft.levels[1].configHash == digest(new_path)
    assert base.levels[1].goals[0]["count"] == 21
    assert draft.levels[1].goals[0]["count"] == 69
    assert draft.levels[1].moves == base.levels[1].moves == 30
    assert draft.levels[1].tileSeed == base.levels[1].tileSeed
    assert draft.levels[1].reward == base.levels[1].reward
    assert draft.levels[1].source == "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L002.json"
    for old, new in zip(base.levels, draft.levels, strict=True):
        if old.level != 2:
            assert old == new, old.level
    return {
        "status": "static_catalog_preflight_pass",
        "changedLevels": [2],
        "previousLevel2SHA256": digest(old_path),
        "observedLevel2SHA256": digest(new_path),
        "candidateCatalogSHA256": digest(draft_path),
        "liveDatabaseChecked": False,
        "replayWorkerChecked": False,
        "catalogActivated": False,
    }


if __name__ == "__main__":
    result = check()
    out = ROOT / "Verification/Evidence/Review249/CatalogPreflight.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result))
