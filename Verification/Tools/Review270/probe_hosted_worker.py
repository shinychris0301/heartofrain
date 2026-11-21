"""Read-only, aggregate provenance probe for the hosted replay worker.

This is an inventory, not a migration or a worker attestation. It prints no
player, attempt, receipt, payment, or credential identifiers. The database is
copied into memory through SQLite's online backup API before inspection.
"""

from __future__ import annotations

from collections import Counter
from contextlib import closing
import hashlib
import json
from pathlib import Path
import sqlite3
import sys


def digest(path: Path) -> str:
    value = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def _backup_versions(root: Path) -> list[dict]:
    found = []
    if not root.is_dir():
        return found
    for folder in sorted(path for path in root.iterdir() if path.is_dir()):
        approval = folder / "approval.json"
        pins = folder / "pins.json"
        manifest = folder / "staging-manifest.json"
        level17 = folder / "C01_L017.json"
        if not all(path.is_file() for path in (approval, pins, manifest, level17)):
            continue
        old_manifest = json.loads(manifest.read_text(encoding="utf-8-sig"))
        old_approval = json.loads(approval.read_text(encoding="utf-8-sig"))
        old_pins = json.loads(pins.read_text(encoding="utf-8-sig"))
        pin17 = old_pins["levels"][16]
        approval_digest, pins_digest, level_digest = digest(approval), digest(pins), digest(level17)
        consistent = (old_manifest["replay"]["approvalSHA256"] == approval_digest
                      and old_approval["files"]["ReplayPins/manifest.json"] == pins_digest
                      and old_approval["files"]["ReplayPins/Levels/C01_L017.json"] == level_digest
                      and pin17["sha256"] == level_digest)
        found.append({"approvalSHA256": approval_digest, "pinsSHA256": pins_digest,
                      "level17SHA256": level_digest, "internallyConsistent": consistent})
    return found


def inspect(manifest_path: Path, backend_path: Path, backup_root: Path) -> dict:
    sys.path.insert(0, str(backend_path))
    from hotr_backend.replay_contract import ApprovedWorker

    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    replay = manifest["replay"]
    source = Path(manifest["dataDirectory"]) / "authority.sqlite3"
    worker = ApprovedWorker(replay["bundle"], replay["approvalFile"],
                            replay["approvalSHA256"], Path(manifest["dataDirectory"]) / "replay-jobs",
                            enabled=True)
    _, pins, pins_sha = worker._verify_bundle()
    current_approval = worker.approval_sha256
    backups = _backup_versions(backup_root)
    attempts = Counter()
    no_replay_states = Counter()
    no_replay_levels = Counter()
    replay_pins = Counter()
    executions = Counter()
    replayed_ids = set()
    replay_metadata = {}
    approvals_by_attempt = {}
    missing_proof = 0
    replay_binding_field_mismatches = 0
    with closing(sqlite3.connect(source.as_uri() + "?mode=ro", uri=True)) as live, closing(sqlite3.connect(":memory:")) as db:
        live.backup(db)
        db.row_factory = sqlite3.Row
        schema = db.execute("SELECT version FROM schema_info").fetchall()
        if len(schema) != 1 or schema[0][0] != 125:
            raise RuntimeError("unexpected_authority_schema")
        if db.execute("PRAGMA quick_check").fetchone()[0] != "ok":
            raise RuntimeError("snapshot_integrity_failed")
        if db.execute("PRAGMA foreign_key_check").fetchone() is not None:
            raise RuntimeError("snapshot_foreign_key_failed")
        for row in db.execute("""SELECT a.id,a.state,a.level,a.moves,a.continues,r.pins_sha,r.level_sha,a.config_hash
            FROM gameplay_attempts a LEFT JOIN replay_attempts r ON r.attempt_id=a.id"""):
            attempts[row["state"]] += 1
            if row["pins_sha"] is None:
                replay_pins["none"] += 1
                no_replay_states[row["state"]] += 1
                no_replay_levels[row["level"]] += 1
            else:
                replayed_ids.add(row["id"])
                if row["level_sha"] != row["config_hash"]:
                    raise RuntimeError("replay_level_mismatch")
                pin = pins["levels"][row["level"] - 1]
                if (row["pins_sha"] != pins_sha or pin["sha256"] != row["config_hash"]
                        or pin["moves"] != row["moves"] - row["continues"] * 5):
                    replay_binding_field_mismatches += 1
                replay_metadata[row["id"]] = (current_approval, row["pins_sha"], row["level"],
                                              row["config_hash"], row["moves"] - row["continues"] * 5)
                replay_pins[row["pins_sha"]] += 1
        for row in db.execute("SELECT attempt_id,state,result_json FROM replay_operations"):
            if row["state"] != "Committed":
                continue
            if not row["result_json"]:
                missing_proof += 1
                continue
            result = json.loads(row["result_json"])
            approval = result.get("execution", {}).get("approvalSHA256")
            if not isinstance(approval, str) or len(approval) != 64:
                missing_proof += 1
            else:
                executions[approval] += 1
                approvals_by_attempt.setdefault(row["attempt_id"], set()).add(approval)
        replay_backfill_eligible = (len(replayed_ids) if not replay_binding_field_mismatches
                                    and not missing_proof
                                    and all(approvals_by_attempt.get(attempt) == {current_approval}
                                            for attempt in replayed_ids) else 0)
        rehearsed_bindings = 0
        if replay_backfill_eligible:
            # The online backup lives only in RAM. This exercises the exact
            # binding row shape without touching the authority or its schema.
            db.execute("""CREATE TEMP TABLE review270_attempt_bindings (
                attempt_id TEXT PRIMARY KEY, approval_sha256 TEXT NOT NULL,
                pins_sha256 TEXT NOT NULL, level INTEGER NOT NULL,
                level_sha256 TEXT NOT NULL, initial_moves INTEGER NOT NULL)""")
            db.executemany("INSERT INTO review270_attempt_bindings VALUES(?,?,?,?,?,?)",
                           ((attempt, *replay_metadata[attempt]) for attempt in replayed_ids))
            rehearsed_bindings = db.execute("SELECT COUNT(*) FROM review270_attempt_bindings").fetchone()[0]
            if rehearsed_bindings != replay_backfill_eligible:
                raise RuntimeError("binding_rehearsal_count_mismatch")
    known_backups = [item for item in backups if item["internallyConsistent"]]
    known_pins = {pins_sha} | {item["pinsSHA256"] for item in known_backups}
    known_approvals = {current_approval} | {item["approvalSHA256"] for item in known_backups}
    return {"status": "read_only_provenance_inventory", "schemaVersion": 125,
            "currentWorker": {"approvalSHA256": current_approval, "pinsSHA256": pins_sha,
                              "level17SHA256": pins["levels"][16]["sha256"], "fullBundleVerified": True},
            "level17Backups": backups,
            "attemptsByState": dict(sorted(attempts.items())), "replayAttemptsByPins": dict(sorted(replay_pins.items())),
            "committedExecutionsByApproval": dict(sorted(executions.items())),
            "committedExecutionsWithoutApprovalProof": missing_proof,
            "replayedAttemptsWithoutExecutionProof": len(replayed_ids - approvals_by_attempt.keys()),
            "replayedAttemptsWithConflictingApprovals": sum(len(values) != 1 for attempt, values in approvals_by_attempt.items()
                                                           if attempt in replayed_ids),
            "replayedAttemptsByApproval": dict(sorted(Counter(next(iter(approvals_by_attempt[attempt]))
                                                       for attempt in replayed_ids if len(approvals_by_attempt.get(attempt, ())) == 1).items())),
            "replayBindingFieldMismatchCount": replay_binding_field_mismatches,
            "replayBackfillEligible": replay_backfill_eligible,
            "rehearsedBindingsInMemory": rehearsed_bindings,
            "unknownReplayPinCount": sum(count for pin, count in replay_pins.items() if pin != "none" and pin not in known_pins),
            "unknownExecutionApprovalCount": sum(count for approval, count in executions.items() if approval not in known_approvals),
            "attemptsWithoutReplayPin": replay_pins["none"],
            "attemptsWithoutReplayByState": dict(sorted(no_replay_states.items())),
            "attemptsWithoutReplayByLevel": dict(sorted(no_replay_levels.items())),
            "historicalWorkerProvenanceVerified": False, "migrationReady": False,
            "catalogActivated": False}


if __name__ == "__main__":
    manifest_path, backend_path, backup_root = map(Path, sys.argv[1:4])
    print(json.dumps(inspect(manifest_path, backend_path, backup_root), indent=2, sort_keys=True))
