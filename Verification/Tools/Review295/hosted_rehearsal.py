"""Fresh VPS SDK125 snapshot and schema126 worker-routing rehearsal on a copy.

The PowerShell wrapper stops the service only for snapshot(), then restarts it
before rehearse(). No command in this file changes the live authority.
"""

import argparse
from contextlib import closing
import hashlib
import json
from pathlib import Path
import sqlite3
import subprocess
import sys


OLD_CATALOG_SHA = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"
OLD_APPROVAL_SHA = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"
OLD_PINS_SHA = "f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f"
NEW_CATALOG_SHA = "7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086"
NEW_APPROVAL_SHA = "a8730714538a98c2dd71a3707888c35b7f819bf02cb060e6825c13e84c5d9e05"


def sha(path):
    value = hashlib.sha256()
    with Path(path).open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def require(condition, code):
    if not condition:
        raise RuntimeError(code)


def inputs(root, manifest_file, hosted_backend, archive):
    root = Path(root).resolve(strict=True)
    manifest_file = Path(manifest_file).resolve(strict=True)
    hosted_backend = Path(hosted_backend).resolve(strict=True)
    archive = Path(archive).resolve(strict=True)
    require(str(root).lower().startswith('c:\\programdata\\heartoftherain\\review295inputs'),
            "private_inputs_required")
    expected = json.loads((root / "InputManifest.json").read_text(encoding="utf-8"))
    actual = {path.relative_to(root).as_posix(): sha(path) for path in root.rglob("*")
              if path.is_file() and path.name != "InputManifest.json"
              and path.relative_to(root).parts[0] != "scratch-jobs"}
    require(actual == expected, "input_file_set_or_hash_changed")
    require(sha(root / "Candidate/levels.json") == NEW_CATALOG_SHA and
            sha(root / "Local_Approval.json") == NEW_APPROVAL_SHA and
            sha(hosted_backend / "config/levels.json") == OLD_CATALOG_SHA,
            "catalog_or_approval_changed")
    manifest = json.loads(manifest_file.read_text(encoding="utf-8-sig"))
    require(manifest["replay"]["approvalSHA256"] == OLD_APPROVAL_SHA,
            "hosted_worker_approval_changed")
    require((archive / "receipt.json").is_file() and
            (archive / "approval.json").is_file() and
            sha(archive / "approval.json") == OLD_APPROVAL_SHA,
            "archived_worker_missing")
    sys.path.insert(0, str(root / "Backend"))
    from hotr_backend import sdk_schema125
    from hotr_backend.replay_contract import ApprovedWorker

    data = Path(manifest["dataDirectory"])
    source = data / "authority.sqlite3"
    require(source.is_file(), "hosted_database_missing")
    jobs = root / "scratch-jobs"
    jobs.mkdir(exist_ok=True)
    old = ApprovedWorker(archive / "Worker", archive / "approval.json", OLD_APPROVAL_SHA,
                         jobs, enabled=True)
    new = ApprovedWorker(root / "Worker", root / "Local_Approval.json", NEW_APPROVAL_SHA,
                         jobs, enabled=True)
    _, old_pins, old_pins_sha = old._verify_bundle()
    _, new_pins, new_pins_sha = new._verify_bundle()
    require(old_pins_sha == OLD_PINS_SHA and
            new_pins_sha == "a19a9296b30050ef94c2e03d59345a2edcb4fb0087c29bd8085db94a721194a6",
            "worker_pins_changed")
    return root, source, old, new, old_pins, new_pins, sdk_schema125


def preflight(root, manifest_file, hosted_backend, archive):
    _, source, _, _, _, _, sdk = inputs(root, manifest_file, hosted_backend, archive)
    with closing(sqlite3.connect(source.as_uri() + "?mode=ro", uri=True)) as live, \
            closing(sqlite3.connect(":memory:")) as copy:
        live.backup(copy)
        sdk.validate_sdk_database(copy)
        pending = copy.execute("SELECT COUNT(*) FROM replay_operations WHERE state IN ('Pending','Running')").fetchone()[0]
        slot = copy.execute("SELECT operation_id,lease_token,lease_until FROM replay_worker_slot WHERE id=1").fetchone()
        require(pending == 0 and slot == (None, None, 0), "replay_work_in_progress")
        return {"status": "PASS_LIVE_READ_ONLY_PREFLIGHT", "schemaVersion": 125,
                "attempts": copy.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0],
                "pendingReplayOperations": pending, "workerSlotFree": True}


def snapshot(root, manifest_file, hosted_backend, archive, destination):
    _, source, _, _, _, _, sdk = inputs(root, manifest_file, hosted_backend, archive)
    destination = Path(destination).resolve(strict=True)
    require(str(destination).lower().startswith('c:\\programdata\\heartoftherain\\review295backup\\')
            and not any(destination.iterdir()), "fresh_private_backup_required")
    state = subprocess.run(["sc.exe", "query", "HOTRStaging"], capture_output=True,
                           text=True, timeout=10, check=True).stdout
    require("STOPPED" in state and "RUNNING" not in state, "service_must_be_stopped")
    source_sha = sha(source)
    backup = destination / "authority-sdk125.sqlite3"
    with closing(sqlite3.connect(source.as_uri() + "?mode=ro", uri=True)) as live, \
            closing(sqlite3.connect(backup)) as copy:
        sdk.validate_sdk_database(live)
        live.backup(copy)
        sdk.validate_sdk_database(copy)
        count = copy.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
    require(sha(source) == source_sha, "authority_changed_during_snapshot")
    receipt = {"status": "PASS_STOPPED_SDK125_SNAPSHOT", "attempts": count,
               "backupSHA256": sha(backup), "sourceSHA256": source_sha,
               "liveAuthorityChanged": False, "serviceRestarted": False,
               "productionCatalogChanged": False}
    (destination / "snapshot.json").write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
    return receipt


def replay_job(binding, seed):
    return {"version": 1, "level": binding.level, "initialMoves": binding.initial_moves,
            "seed": seed, "jobId": f"{seed:032x}", "playerId": "a" * 32,
            "attemptId": f"{seed + 100:032x}", "pinsSHA256": binding.pins_sha256,
            "levelSHA256": binding.level_sha256, "startReceiptId": "wallet/" + "b" * 64,
            "starting": [0, 0, 0, 0], "actions": [], "receipts": []}


def rehearse(root, manifest_file, hosted_backend, archive, destination):
    root, _, old, new, old_pins, new_pins, sdk = inputs(
        root, manifest_file, hosted_backend, archive)
    destination = Path(destination).resolve(strict=True)
    require(str(destination).lower().startswith('c:\\programdata\\heartoftherain\\review295backup\\'),
            "private_backup_required")
    proof = json.loads((destination / "snapshot.json").read_text(encoding="utf-8"))
    backup = destination / "authority-sdk125.sqlite3"
    require(proof["status"] == "PASS_STOPPED_SDK125_SNAPSHOT" and
            sha(backup) == proof["backupSHA256"], "snapshot_changed")
    from hotr_backend.campaign_history_audit247 import audit
    from hotr_backend.campaign_history_migration271 import (
        _rehearse_sdk125_history, _rollback_sdk125_history, logical_digest)
    from hotr_backend.campaign_copy_runtime273 import _preflight
    from hotr_backend.replay_versions117 import AttemptVersion, WorkerRegistry
    from hotr_backend.wallet_schemas import LevelCatalog

    audit_result = audit(backup, Path(hosted_backend) / "config/levels.json",
                         root / "Candidate/levels.json")
    require(audit_result["attemptsByCatalog"]["unknown"] == 0 and
            audit_result["pendingReplayOperations"] == 0 and
            not audit_result["workerSlotOccupied"], "snapshot_history_blocker")
    work = destination / "authority-working.sqlite3"
    require(not work.exists(), "working_copy_already_exists")
    with closing(sqlite3.connect(backup.as_uri() + "?mode=ro", uri=True)) as source, \
            closing(sqlite3.connect(work)) as copy:
        source.backup(copy)
    with closing(sqlite3.connect(work)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        tables = [row[0] for row in db.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
        original_digest = logical_digest(db, tables)
        migrated = _rehearse_sdk125_history(db, OLD_APPROVAL_SHA, OLD_PINS_SHA, old_pins,
                                            "vps_disk_copy_schema126_rehearsal")
    registry = WorkerRegistry([old, new], NEW_APPROVAL_SHA)
    catalog = LevelCatalog.model_validate_json((root / "Candidate/levels.json").read_bytes())
    _preflight(work, registry, catalog)
    old_pin, new_pin = old_pins["levels"][13], new_pins["levels"][13]
    old_binding = AttemptVersion(OLD_APPROVAL_SHA, OLD_PINS_SHA, 14,
                                 old_pin["sha256"], old_pin["moves"])
    new_binding = registry.reserve_binding(14, new_pin["sha256"], new_pin["moves"])
    old_result = registry.run(old_binding, replay_job(old_binding, 29501))["result"]
    new_result = registry.run(new_binding, replay_job(new_binding, 29502))["result"]
    require(old_result["outcome"] == new_result["outcome"] == "Playing" and
            old_result["levelSHA256"] != new_result["levelSHA256"],
            "old_new_worker_route_failed")
    with closing(sqlite3.connect(work)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        rollback = _rollback_sdk125_history(db, original_digest,
                                             "vps_disk_copy_schema125_rollback")
    with closing(sqlite3.connect(work)) as db:
        sdk.validate_sdk_database(db)
        require(db.execute("PRAGMA quick_check").fetchall() == [("ok",)],
                "rolled_back_copy_integrity_failed")
    require(sha(backup) == proof["backupSHA256"] and
            rollback["preservedDataDigest"] == original_digest,
            "snapshot_or_rollback_digest_changed")
    result = {"status": "PASS_VPS_SCHEMA126_COPY_AND_ROLLBACK",
              "attempts": audit_result["attemptsTotal"],
              "attemptsByCatalog": audit_result["attemptsByCatalog"],
              "migrationCounts": {key: migrated[key] for key in
                                  ("attemptsTotal", "replayProofBindings",
                                   "futureLegacyRoutes", "terminalNoReplay")},
              "oldLevel14SHA256": old_pin["sha256"],
              "newLevel14SHA256": new_pin["sha256"],
              "oldAndNewWorkerOpenings": True,
              "schema126HistoryPreflight": True,
              "originalDataDigest": original_digest,
              "rollbackDataDigest": rollback["preservedDataDigest"],
              "backupSHA256": proof["backupSHA256"],
              "liveAuthorityChanged": False, "catalogActivated": False,
              "ownerLauncherStarted": False}
    (destination / "rehearsal.json").write_text(json.dumps(result, indent=2) + "\n",
                                                  encoding="utf-8")
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("preflight", "snapshot", "rehearse"))
    parser.add_argument("inputs")
    parser.add_argument("manifest")
    parser.add_argument("hosted_backend")
    parser.add_argument("old_archive")
    parser.add_argument("destination", nargs="?")
    args = parser.parse_args()
    base = (args.inputs, args.manifest, args.hosted_backend, args.old_archive)
    result = preflight(*base) if args.command == "preflight" else (
        snapshot(*base, args.destination) if args.command == "snapshot" else
        rehearse(*base, args.destination))
    print(json.dumps(result, sort_keys=True))


if __name__ == "__main__":
    main()
