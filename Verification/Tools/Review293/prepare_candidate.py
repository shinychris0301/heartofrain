"""Pin the current 50 authored levels into a new, isolated replay candidate.

The Review 269/272 artifacts remain immutable history. This script does not
change the hosted catalog, worker, database, or release snapshot.
"""

from __future__ import annotations

import hashlib
import importlib.util
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
OLD = ROOT / "Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json"
CATALOG = ROOT / "Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json"
REPORT = ROOT / "Verification/Evidence/Review293/CatalogPreflight.json"
PROJECT = ROOT / ".verification-cache/Review293/Project"
EXPECTED_CHANGED = list(range(8, 15))


def module(path: Path, name: str):
    spec = importlib.util.spec_from_file_location(name, path)
    loaded = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(loaded)
    return loaded


def sha(raw: bytes) -> str:
    return hashlib.sha256(raw).hexdigest()


def candidate() -> tuple[dict, dict]:
    generator = module(ROOT / "Verification/Tools/Review269/build_current_catalog.py",
                       "review269_generator")
    draft, source_report = generator.prepare()
    old = json.loads(OLD.read_text(encoding="utf-8-sig"))
    changed = [new["level"] for new, previous in zip(draft["levels"], old["levels"])
               if new != previous]
    if changed != EXPECTED_CHANGED:
        raise ValueError(f"unexpected changed levels: {changed}")
    if draft["levels"][13]["sourceSHA256"] != (
            "b3b1307577cbdfcf4bf10b350b139edbb7f1eab606454f7742a2416afabb9c3f"):
        raise ValueError("Level 14 phone-tested source changed")
    return draft, {"status": "PASS_CURRENT_50_DRAFT_PREFLIGHT",
                   "changedSinceReview269": changed,
                   "changedSinceHosted": source_report["changedLevels"],
                   "hostedCatalogSHA256": source_report["activeCatalogSHA256"],
                   "hostedCatalogChanged": False, "workerApproved": False}


def prepare() -> dict:
    if ROOT.drive.upper() != "E:" or PROJECT.drive.upper() != "E:":
        raise ValueError("E drive required for project and build inputs")
    draft, report = candidate()
    if CATALOG.exists() or REPORT.exists() or PROJECT.exists():
        raise ValueError("Review 293 output already exists; preserve previous attempt")
    CATALOG.parent.mkdir(parents=True, exist_ok=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    CATALOG.write_text(json.dumps(draft, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    report["draftSHA256"] = sha(CATALOG.read_bytes())
    REPORT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    builder = module(ROOT / "Verification/Tools/Review272/prepare_candidate.py",
                     "review272_builder")
    builder.CATALOG = CATALOG
    builder.OUTPUT = PROJECT
    prepared = builder.prepare()
    if prepared["catalogSHA256"] != report["draftSHA256"]:
        raise ValueError("worker preparation catalog pin mismatch")
    return {"status": "PASS_ISOLATED_REVIEW293_PREPARATION",
            "changedLevels": report["changedSinceReview269"],
            "catalogSHA256": report["draftSHA256"],
            "pinsSHA256": prepared["pinsSHA256"],
            "workerApproved": False, "productionEnabled": False}


if __name__ == "__main__":
    print(json.dumps(prepare()))
