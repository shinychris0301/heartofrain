"""Read-only Chapter 1 catalog/level consistency check for Review246.

This is not a live database, worker, or deployment check. It does not change
Backend/config/levels.json or activate the draft catalog.
"""

from __future__ import annotations

import hashlib
import json
from pathlib import Path
import sys


ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.wallet_schemas import LevelCatalog  # noqa: E402

ACTIVE = ROOT / "Backend/config/levels.json"
NINE_COLUMNS = ROOT / "Verification/Campaign/NineColumns228/ServerLevelCatalog.DRAFT.json"
DRAFT = ROOT / "Verification/Campaign/MatchAdaptation245/ServerLevelCatalog.DRAFT.json"
MAIN = ROOT / "Unity/Assets/HeartOfTheRain"
OUT = ROOT / "Verification/Evidence/Review246/CatalogPreflight.json"


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check() -> dict:
    active = LevelCatalog.model_validate_json(ACTIVE.read_bytes())
    intermediate = LevelCatalog.model_validate_json(NINE_COLUMNS.read_bytes())
    draft = LevelCatalog.model_validate_json(DRAFT.read_bytes())
    assert [row.level for row in active.levels] == list(range(1, 51))
    assert [row.level for row in intermediate.levels] == list(range(1, 51))
    assert [row.level for row in draft.levels] == list(range(1, 51))
    active_changes, geometry_changes, ftue_changes = [], [], []
    for old, middle, new in zip(active.levels, intermediate.levels, draft.levels, strict=True):
        number = old.level
        name = f"C01_L{number:03d}.json"
        current_source = MAIN / "M47/Data/Levels" / name
        legacy_source = MAIN / "Resources/HOTR_LegacyLevels117" / name
        geometry_source = ROOT / "Verification/Campaign/NineColumns228/Levels" / name
        assert old.sourceSHA256 == old.configHash, number
        assert old.sourceSHA256 in (digest(legacy_source), digest(geometry_source)), number
        assert middle.sourceSHA256 == middle.configHash == digest(geometry_source), number
        assert new.sourceSHA256 == new.configHash == digest(current_source), number
        assert new.goals == json.loads(current_source.read_text(encoding="utf-8-sig"))["goals"], number
        assert old.tileSeed == new.tileSeed, number
        assert old.reward == new.reward, number
        if old.sourceSHA256 != middle.sourceSHA256:
            geometry_changes.append(number)
        if middle.sourceSHA256 != new.sourceSHA256:
            ftue_changes.append(number)
        if old.sourceSHA256 != new.sourceSHA256:
            active_changes.append(number)
    assert ftue_changes == list(range(1, 16)), ftue_changes
    return {
        "status": "static_catalog_preflight_pass",
        "activeToCandidateChangedLevels": active_changes,
        "priorGeometryChangedLevels": geometry_changes,
        "newFTUEChangedLevels": ftue_changes,
        "unchangedSinceNineColumns": 35,
        "activeCatalogSHA256": digest(ACTIVE),
        "nineColumnsDraftSHA256": digest(NINE_COLUMNS),
        "draftCatalogSHA256": digest(DRAFT),
        "liveDatabaseChecked": False,
        "replayWorkerBundleChecked": False,
        "catalogActivated": False,
        "productionReady": False,
    }


if __name__ == "__main__":
    result = check()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
