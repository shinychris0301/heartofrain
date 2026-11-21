"""Read-only attempt-history inventory for a stopped SQLite backup.

This does not migrate attempts, attribute a historical worker, or approve a
catalog cutover. It reports counts only, never player or purchase identifiers.
"""

from __future__ import annotations

import argparse
from collections import Counter
from contextlib import closing
import hashlib
import json
from pathlib import Path
import re
import sqlite3

from .operations import _validate
from .sdk_schema125 import SDK_SCHEMA_VERSION, validate_sdk_database
from .staging_empty_versioned_upgrade117 import _validate16
from .wallet_schemas import LevelCatalog


class HistoryAuditError(ValueError):
    pass


def _digest(path: Path) -> str:
    value = hashlib.sha256()
    with path.open('rb') as source:
        for block in iter(lambda: source.read(1024 * 1024), b''):
            value.update(block)
    return value.hexdigest()


def _catalog(path: Path) -> LevelCatalog:
    catalog = LevelCatalog.model_validate_json(path.read_bytes())
    if [level.level for level in catalog.levels] != list(range(1, 51)):
        raise HistoryAuditError('catalog_levels_invalid')
    if any(level.sourceSHA256 != level.configHash for level in catalog.levels):
        raise HistoryAuditError('catalog_hash_invalid')
    return catalog


def audit(snapshot: Path, active_catalog: Path, candidate_catalog: Path) -> dict:
    """Inspect a standalone SQLite backup, without modifying any input file."""
    snapshot = Path(snapshot).resolve(strict=True)
    if not snapshot.is_file() or snapshot.stat().st_size < 100:
        raise HistoryAuditError('snapshot_invalid')
    if any(Path(str(snapshot) + suffix).exists() for suffix in ('-wal', '-shm', '-journal')):
        raise HistoryAuditError('standalone_snapshot_required')
    old, new = _catalog(Path(active_catalog)), _catalog(Path(candidate_catalog))
    before = _digest(snapshot)
    counts = Counter()
    states = Counter()
    active_states = Counter()
    replay_mismatches = binding_mismatches = 0
    unbound = binding_count = replay_count = pending = 0
    slot_occupied = False
    # immutable=1 prevents SQLite from creating a journal or sidecar during
    # inspection. Only a stopped/backup-produced, standalone file is accepted.
    with closing(sqlite3.connect(snapshot.as_uri() + '?mode=ro&immutable=1', uri=True)) as db:
        db.execute('PRAGMA query_only=ON')
        versions = db.execute('SELECT version FROM schema_info').fetchall()
        if len(versions) != 1 or versions[0][0] not in (15, 16, SDK_SCHEMA_VERSION):
            raise HistoryAuditError('snapshot_schema_unsupported')
        schema = versions[0][0]
        try:
            if schema == 16:
                _validate16(db)
            elif schema == SDK_SCHEMA_VERSION:
                # Older deployed SDK125 validators accept only (db); both
                # signatures perform full validation when called this way.
                validate_sdk_database(db)
            else:
                _validate(db)
        except Exception as error:
            raise HistoryAuditError('snapshot_integrity_failed') from error
        db.row_factory = sqlite3.Row
        attempts = db.execute('SELECT id,level,config_hash,moves,continues,state FROM gameplay_attempts').fetchall()
        for row in attempts:
            level, initial = row['level'], row['moves'] - row['continues'] * 5
            old_row, new_row = old.levels[level - 1], new.levels[level - 1]
            old_match = row['config_hash'] == old_row.configHash and initial == old_row.moves
            new_match = row['config_hash'] == new_row.configHash and initial == new_row.moves
            category = ('shared' if old_match and new_match else 'active_only' if old_match
                        else 'candidate_only' if new_match else 'unknown')
            counts[category] += 1
            states[row['state']] += 1
            if row['state'] in ('Reserved', 'Started', 'AwaitingContinuation'):
                active_states[category] += 1
        replay_rows = db.execute('''SELECT a.config_hash,r.level_sha,r.pins_sha
            FROM replay_attempts r LEFT JOIN gameplay_attempts a ON a.id=r.attempt_id''').fetchall()
        replay_count = len(replay_rows)
        replay_mismatches = sum(row['config_hash'] != row['level_sha'] or
                                re.fullmatch('[0-9a-f]{64}', row['pins_sha'] or '') is None
                                for row in replay_rows)
        pending = db.execute("SELECT COUNT(*) FROM replay_operations WHERE state IN ('Pending','Running')").fetchone()[0]
        slot = db.execute('SELECT operation_id,lease_token,lease_until FROM replay_worker_slot WHERE id=1').fetchone()
        if slot is None:
            raise HistoryAuditError('worker_slot_missing')
        slot_occupied = bool(slot['operation_id'] is not None or slot['lease_token'] is not None or slot['lease_until'] != 0)
        if schema == 16:
            bindings = db.execute('''SELECT a.id,a.level,a.config_hash,a.moves,a.continues,
                    v.approval_sha256,v.pins_sha256,v.level AS bound_level,
                    v.level_sha256,v.initial_moves
                    FROM gameplay_attempts a LEFT JOIN staging_attempt_version117 v ON v.attempt_id=a.id''').fetchall()
            binding_count = len(bindings) - sum(row['approval_sha256'] is None for row in bindings)
            unbound = len(bindings) - binding_count
            binding_mismatches = sum(row['approval_sha256'] is not None and (
                row['level'] != row['bound_level'] or row['config_hash'] != row['level_sha256'] or
                row['moves'] != row['initial_moves'] + row['continues'] * 5 or
                re.fullmatch('[0-9a-f]{64}', row['approval_sha256']) is None or
                re.fullmatch('[0-9a-f]{64}', row['pins_sha256']) is None)
                for row in bindings)
        else:
            unbound = len(attempts)
    if _digest(snapshot) != before:
        raise HistoryAuditError('snapshot_changed_during_audit')
    blockers = []
    if counts['unknown']:
        blockers.append('unknown_level_definitions')
    if replay_mismatches:
        blockers.append('replay_level_mismatch')
    if binding_mismatches:
        blockers.append('binding_field_mismatch')
    if unbound:
        blockers.append('historical_worker_provenance_required')
    if pending or slot_occupied:
        blockers.append('unfinished_replay_work')
    return {
        'status': 'read_only_history_audit', 'schemaVersion': schema,
        'snapshotSHA256': before,
        'attemptsTotal': len(attempts), 'attemptsByState': dict(sorted(states.items())),
        'attemptsByCatalog': {key: counts[key] for key in ('active_only', 'candidate_only', 'shared', 'unknown')},
        'activeAttemptsByCatalog': {key: active_states[key] for key in ('active_only', 'candidate_only', 'shared', 'unknown')},
        'replayAttempts': replay_count, 'replayLevelMismatches': replay_mismatches,
        'pendingReplayOperations': pending, 'workerSlotOccupied': slot_occupied,
        'boundAttempts': binding_count, 'unboundAttempts': unbound,
        'bindingFieldMismatches': binding_mismatches, 'blockers': blockers,
        'historicalWorkerProvenanceVerified': False, 'workerBundlesVerified': False,
        'catalogActivated': False, 'migrationReady': False,
    }


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--snapshot', type=Path, required=True)
    parser.add_argument('--active-catalog', type=Path, required=True)
    parser.add_argument('--candidate-catalog', type=Path, required=True)
    args = parser.parse_args()
    try:
        result = audit(args.snapshot, args.active_catalog, args.candidate_catalog)
    except (OSError, sqlite3.Error, HistoryAuditError, ValueError) as error:
        parser.exit(2, f'audit failed: {type(error).__name__}\n')
    print(json.dumps(result, indent=2, sort_keys=True))


if __name__ == '__main__':
    main()
