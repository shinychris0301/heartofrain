"""Read-only check of the observed Level 1 catalog candidate.

This validates source files and historical hashes. It does not inspect or
activate the VPS database, replay worker, or Android release.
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
    base_path = ROOT / "Verification/Campaign/MatchAdaptation245/ServerLevelCatalog.DRAFT.json"
    next_path = ROOT / "Verification/Campaign/MatchAdaptation248/ServerLevelCatalog.DRAFT.json"
    old_path = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels245/C01_L001.json"
    new_path = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L001.json"
    base = LevelCatalog.model_validate_json(base_path.read_bytes())
    next_catalog = LevelCatalog.model_validate_json(next_path.read_bytes())
    assert len(base.levels) == len(next_catalog.levels) == 50
    assert base.levels[0].sourceSHA256 == base.levels[0].configHash == digest(old_path)
    assert next_catalog.levels[0].sourceSHA256 == next_catalog.levels[0].configHash == digest(new_path)
    assert base.levels[0].goals[0]["count"] == 22
    assert next_catalog.levels[0].goals[0]["count"] == 45
    assert next_catalog.levels[0].moves == base.levels[0].moves == 30
    assert next_catalog.levels[0].tileSeed == base.levels[0].tileSeed
    assert next_catalog.levels[0].reward == base.levels[0].reward
    assert next_catalog.levels[0].source == "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L001.json"
    for old, new in zip(base.levels[1:], next_catalog.levels[1:], strict=True):
        assert old == new, old.level
    return {
        "status": "static_catalog_preflight_pass",
        "changedLevels": [1],
        "previousLevel1SHA256": digest(old_path),
        "observedLevel1SHA256": digest(new_path),
        "candidateCatalogSHA256": digest(next_path),
        "liveDatabaseChecked": False,
        "replayWorkerChecked": False,
        "catalogActivated": False,
    }


if __name__ == "__main__":
    result = check()
    out = ROOT / "Verification/Evidence/Review248/CatalogPreflight.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result))
