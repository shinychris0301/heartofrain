"""SDK125 campaign-history migration transactions for isolated rehearsals.

This module is intentionally absent from service startup, routes and CLI. Its
public entry point accepts memory only; Review274 applies the same private DDL
to a guarded disposable E: copy. Neither path makes the new catalog live.
"""

from collections import Counter, defaultdict
from contextlib import closing
from functools import lru_cache
import hashlib
import json
import re
import sqlite3

from .operations import _objects
from .sdk_schema125 import expected_sdk_objects, validate_sdk_database


SCHEMA_VERSION = 126
TABLE = """CREATE TABLE campaign_attempt_version126 (
 attempt_id TEXT PRIMARY KEY REFERENCES gameplay_attempts(id),
 provenance TEXT NOT NULL CHECK(provenance IN ('replay_proof','future_legacy_route','terminal_no_replay','new_reservation')),
 approval_sha256 TEXT, pins_sha256 TEXT,
 level INTEGER NOT NULL CHECK(level BETWEEN 1 AND 50),
 level_sha256 TEXT NOT NULL, initial_moves INTEGER NOT NULL CHECK(initial_moves BETWEEN 1 AND 1000),
 CHECK((provenance='terminal_no_replay' AND approval_sha256 IS NULL AND pins_sha256 IS NULL)
    OR (provenance<>'terminal_no_replay' AND approval_sha256 IS NOT NULL AND pins_sha256 IS NOT NULL)))"""
IMMUTABLE_UPDATE = """CREATE TRIGGER campaign_attempt_version126_no_update
 BEFORE UPDATE ON campaign_attempt_version126 BEGIN
 SELECT RAISE(ABORT,'attempt version is immutable'); END"""
IMMUTABLE_DELETE = """CREATE TRIGGER campaign_attempt_version126_no_delete
 BEFORE DELETE ON campaign_attempt_version126 BEGIN
 SELECT RAISE(ABORT,'attempt version is immutable'); END"""


class HistoryMigrationError(ValueError):
    pass


def need(condition, reason):
    if not condition:
        raise HistoryMigrationError(reason)


@lru_cache(maxsize=1)
def expected_schema126():
    with closing(sqlite3.connect(":memory:")) as db:
        for kind in ("table", "index", "trigger", "view"):
            for typ, _, _, sql in expected_sdk_objects():
                if typ == kind:
                    db.execute(sql)
        for sql in (TABLE, IMMUTABLE_UPDATE, IMMUTABLE_DELETE):
            db.execute(sql)
        return _objects(db)


def logical_digest(db, tables):
    """Hash all pre-existing table contents, including SDK commerce columns."""
    value = hashlib.sha256()
    for table in tables:
        need(re.fullmatch(r"[A-Za-z_][A-Za-z_0-9]*", table) is not None, "table_name_invalid")
        columns = [row[1] for row in db.execute(f'PRAGMA table_info("{table}")')]
        need(bool(columns), "table_columns_missing")
        quoted = ",".join('"' + column + '"' for column in columns)
        value.update(repr((table, tuple(columns))).encode("utf-8"))
        for row in db.execute(f'SELECT {quoted} FROM "{table}" ORDER BY {quoted}'):
            value.update(repr(tuple(row)).encode("utf-8"))
            value.update(b"\n")
    return value.hexdigest()


def rehearse_sdk125_history(db, approval_sha256, pins_sha256, pins):
    """Upgrade only an in-memory SQLite backup; no filesystem path is accepted."""
    need(db.execute("PRAGMA database_list").fetchone()[2] == "", "memory_database_required")
    return _rehearse_sdk125_history(db, approval_sha256, pins_sha256, pins,
                                    "in_memory_sdk125_history_rehearsal")


def _rehearse_sdk125_history(db, approval_sha256, pins_sha256, pins, status):
    """Shared transactional DDL for the memory and guarded disk-copy rehearsals."""
    old_factory = db.row_factory
    try:
        db.row_factory = None
        validate_sdk_database(db)
        need(re.fullmatch(r"[0-9a-f]{64}", approval_sha256 or "") is not None, "approval_invalid")
        need(re.fullmatch(r"[0-9a-f]{64}", pins_sha256 or "") is not None, "pins_invalid")
        need(type(pins) is dict and type(pins.get("levels")) is list and len(pins["levels"]) == 50,
             "worker_pins_invalid")
        levels = pins["levels"]
        for number, pin in enumerate(levels, 1):
            need(type(pin) is dict and pin.get("level") == number
                 and re.fullmatch(r"[0-9a-f]{64}", pin.get("sha256", "")) is not None
                 and type(pin.get("moves")) is int and 1 <= pin["moves"] <= 1000, "worker_pins_invalid")
        pending = db.execute("SELECT COUNT(*) FROM replay_operations WHERE state IN ('Pending','Running')").fetchone()[0]
        slot = db.execute("SELECT operation_id,lease_token,lease_until FROM replay_worker_slot WHERE id=1").fetchone()
        need(pending == 0 and slot is not None and slot == (None, None, 0), "replay_work_in_progress")
        tables = [row[0] for row in db.execute("SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
        original_digest = logical_digest(db, tables)
        proofs = defaultdict(set)
        for attempt_id, state, raw in db.execute("SELECT attempt_id,state,result_json FROM replay_operations"):
            if state != "Committed":
                continue
            need(raw is not None, "replay_execution_proof_missing")
            try:
                approval = json.loads(raw)["execution"]["approvalSHA256"]
            except (KeyError, TypeError, ValueError) as error:
                raise HistoryMigrationError("replay_execution_proof_missing") from error
            need(approval == approval_sha256, "replay_execution_approval_mismatch")
            proofs[attempt_id].add(approval)
        rows = db.execute("""SELECT a.id,a.level,a.config_hash,a.moves,a.continues,a.state,
                            r.pins_sha,r.level_sha FROM gameplay_attempts a
                            LEFT JOIN replay_attempts r ON r.attempt_id=a.id""").fetchall()
        counts = Counter()
        bindings = []
        for attempt_id, level, level_sha, moves, continues, state, replay_pins, replay_level in rows:
            need(type(level) is int and 1 <= level <= 50, "attempt_level_invalid")
            pin = levels[level - 1]
            initial = moves - continues * 5
            need(level_sha == pin["sha256"] and initial == pin["moves"], "attempt_worker_level_mismatch")
            if replay_pins is not None:
                need(replay_pins == pins_sha256 and replay_level == level_sha and
                     proofs.get(attempt_id) == {approval_sha256}, "replay_provenance_missing")
                provenance, approval, pins_hash = "replay_proof", approval_sha256, pins_sha256
            elif state in ("Won", "Lost"):
                need(attempt_id not in proofs, "terminal_replay_proof_conflict")
                provenance, approval, pins_hash = "terminal_no_replay", None, None
            elif state in ("Reserved", "Started", "AwaitingContinuation"):
                need(attempt_id not in proofs, "active_replay_proof_conflict")
                # This selects the retained old worker for a future first
                # replay. It makes no claim that the worker ran previously.
                provenance, approval, pins_hash = "future_legacy_route", approval_sha256, pins_sha256
            else:
                raise HistoryMigrationError("attempt_state_invalid")
            bindings.append((attempt_id, provenance, approval, pins_hash, level, level_sha, initial))
            counts[provenance] += 1
        need(len(bindings) == db.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0],
             "attempt_count_changed")
        attempt_ids = {row[0] for row in rows}
        need(all(attempt_id in attempt_ids for attempt_id in proofs), "orphan_replay_proof")
        try:
            db.execute("BEGIN IMMEDIATE")
            # Close the gap between the read audit and acquiring the writer lock.
            need(logical_digest(db, tables) == original_digest, "source_data_changed")
            for sql in (TABLE, IMMUTABLE_UPDATE, IMMUTABLE_DELETE):
                db.execute(sql)
            db.executemany("INSERT INTO campaign_attempt_version126 VALUES(?,?,?,?,?,?,?)", bindings)
            db.execute("UPDATE schema_info SET version=?", (SCHEMA_VERSION,))
            need(_objects(db) == expected_schema126(), "schema126_mismatch")
            need(db.execute("PRAGMA quick_check").fetchall() == [("ok",)]
                 and db.execute("PRAGMA foreign_key_check").fetchone() is None, "copy_integrity_failed")
            need(logical_digest(db, tables) == original_digest, "source_data_changed")
            need(db.execute("SELECT COUNT(*) FROM campaign_attempt_version126").fetchone()[0] == len(bindings),
                 "binding_count_mismatch")
            db.commit()
        except BaseException:
            db.rollback()
            raise
        return {"status": status, "copySchemaVersion": SCHEMA_VERSION,
                "attemptsTotal": len(bindings), "replayProofBindings": counts["replay_proof"],
                "futureLegacyRoutes": counts["future_legacy_route"],
                "terminalNoReplay": counts["terminal_no_replay"],
                "originalDataDigest": original_digest, "preservedDataDigest": logical_digest(db, tables),
                "sourceDatabaseChanged": False, "serviceChanged": False, "catalogActivated": False,
                "migrationReady": False}
    finally:
        db.row_factory = old_factory


def rollback_memory_rehearsal(db, expected_data_digest):
    """Return only an in-memory rehearsal copy to exact SDK125 schema."""
    need(db.execute("PRAGMA database_list").fetchone()[2] == "", "memory_database_required")
    return _rollback_sdk125_history(db, expected_data_digest,
                                    "in_memory_sdk125_rollback_rehearsal")


def _rollback_sdk125_history(db, expected_data_digest, status):
    """Shared rollback transaction; refuses any post-migration reservation."""
    need(not db.in_transaction, "rollback_transaction_active")
    need(re.fullmatch(r"[0-9a-f]{64}", expected_data_digest or "") is not None,
         "rollback_digest_invalid")
    old_factory = db.row_factory
    try:
        db.row_factory = None
        need(db.execute("SELECT version FROM schema_info").fetchall() == [(SCHEMA_VERSION,)]
             and _objects(db) == expected_schema126(), "rollback_schema126_required")
        need(db.execute("SELECT 1 FROM campaign_attempt_version126 WHERE provenance='new_reservation' LIMIT 1").fetchone() is None,
             "rollback_new_attempts_present")
        tables = [row[0] for row in db.execute("""SELECT name FROM sqlite_master
            WHERE type='table' AND name NOT IN ('schema_info','campaign_attempt_version126') ORDER BY name""")]
        need(logical_digest(db, tables) == expected_data_digest, "rollback_source_data_changed")
        try:
            db.execute("BEGIN IMMEDIATE")
            need(db.execute("SELECT 1 FROM campaign_attempt_version126 WHERE provenance='new_reservation' LIMIT 1").fetchone() is None,
                 "rollback_new_attempts_present")
            need(logical_digest(db, tables) == expected_data_digest, "rollback_source_data_changed")
            db.execute("DROP TRIGGER campaign_attempt_version126_no_update")
            db.execute("DROP TRIGGER campaign_attempt_version126_no_delete")
            db.execute("DROP TABLE campaign_attempt_version126")
            db.execute("UPDATE schema_info SET version=125")
            validate_sdk_database(db)
            need(logical_digest(db, tables) == expected_data_digest, "rollback_data_mismatch")
            db.commit()
        except BaseException:
            db.rollback()
            raise
        return {"status": status, "copySchemaVersion": 125,
                "preservedDataDigest": expected_data_digest, "sourceDatabaseChanged": False,
                "serviceChanged": False, "catalogActivated": False}
    finally:
        db.row_factory = old_factory
