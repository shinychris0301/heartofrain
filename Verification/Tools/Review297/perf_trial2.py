"""Offline VPS trial of the SDK125 performance prep needed by schema126 runtime."""

from contextlib import closing
import hashlib
import json
from pathlib import Path
import shutil
import sqlite3
import sys


BASE = Path(r"C:\ProgramData\HeartOfTheRain")
APP = Path(r"C:\Apps\HeartOfTheRain\Campaign297\Backend")
SNAPSHOT = BASE / "Review297SwitchDiagnostic3/authority-sdk125.sqlite3"
SNAPSHOT_SHA = "9d01a2338f0aabe3ed989f0cc6af01fd8d086e411a413625eac63f17b1d47791"
ROOT = BASE / "Review297PerfTrial2"
OLD_ARCHIVE = BASE / "ReplayArchive271"
OLD_APPROVAL = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"
OLD_PINS = "f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f"
sys.path.insert(0, str(APP))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def run():
    if not SNAPSHOT.is_file() or sha(SNAPSHOT) != SNAPSHOT_SHA or not ROOT.is_dir() or any(
            path.name not in ("authority-sdk125-working.sqlite3", "replay-jobs")
            for path in ROOT.iterdir()):
        raise RuntimeError("pinned_snapshot_or_fresh_root_required")
    from hotr_backend.storage import Database, remove_performance_objects
    from hotr_backend.service import Authority
    from hotr_backend.wallet import Wallet
    from hotr_backend.campaign_history_migration271 import (
        _rehearse_sdk125_history, _rollback_sdk125_history, logical_digest)
    from hotr_backend.replay_contract import ApprovedWorker
    work = ROOT / "authority-sdk125-working.sqlite3"
    if not work.exists():
        shutil.copy2(SNAPSHOT, work)
    with closing(sqlite3.connect(SNAPSHOT.as_uri() + "?mode=ro", uri=True)) as db:
        tables = [row[0] for row in db.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
        before = logical_digest(db, tables)
        players = db.execute("SELECT COUNT(*) FROM players").fetchone()[0]
    database = Database(work, _sdk_commerce125=True)
    Wallet(Authority(database, APP / "config"), APP / "config")
    with closing(sqlite3.connect(work)) as db:
        after = logical_digest(db, tables)
        maintenance = db.execute(
            "SELECT value FROM perf136_maintenance WHERE key='wallet_backfill'").fetchone()
        integrity = db.execute("PRAGMA quick_check").fetchone() == ("ok",)
    (ROOT / "replay-jobs").mkdir(exist_ok=True)
    old = ApprovedWorker(OLD_ARCHIVE / "Worker", OLD_ARCHIVE / "approval.json",
                         OLD_APPROVAL, ROOT / "replay-jobs", enabled=True)
    _, pins, pins_sha = old._verify_bundle()
    if pins_sha != OLD_PINS or maintenance != (1,) or not integrity:
        raise RuntimeError("performance_prep_invalid")
    with closing(sqlite3.connect(work)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        upgraded = _rehearse_sdk125_history(db, OLD_APPROVAL, OLD_PINS, pins,
                                             "private_perf_prepared_schema126")
        restored = _rollback_sdk125_history(db, upgraded["originalDataDigest"],
                                             "private_perf_prepared_schema125")
        remove_performance_objects(db)
        db.commit()
        if db.execute("PRAGMA quick_check").fetchone() != ("ok",):
            raise RuntimeError("private_perf_trial_integrity_failed")
        restored_exact = (logical_digest(db, tables) == before and
                          db.execute("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'perf136_%'").fetchone() == (0,))
        if not restored_exact:
            raise RuntimeError("performance_prep_exact_rollback_failed")
    result = {"status": "PASS_PRIVATE_PERFORMANCE_PREP",
              "snapshotSHA256": SNAPSHOT_SHA, "players": players,
              "originalTablesUnchanged": before == after,
              "migrationAndRollbackPassed": restored["copySchemaVersion"] == 125,
              "maintenanceTableWasCreated": True, "exactRollback": restored_exact,
              "backupUnchanged": sha(SNAPSHOT) == SNAPSHOT_SHA}
    (ROOT / "report.json").write_text(json.dumps(result, sort_keys=True) + "\n", encoding="utf-8")
    return result


if __name__ == "__main__":
    try:
        print(json.dumps(run(), sort_keys=True))
    except Exception as error:
        code = str(error) if type(error) is RuntimeError and str(error).replace("_", "").isalnum() else type(error).__name__
        print(json.dumps({"status": "BLOCKED_PERF_TRIAL", "code": code}))
        raise SystemExit(1) from None
