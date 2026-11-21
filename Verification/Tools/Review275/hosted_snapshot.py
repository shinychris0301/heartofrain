"""Aggregate SDK125 disk-copy rehearsal on the stopped Windows VPS service.

Run only through Review275HostedBackup.ps1. The authority is opened read-only;
its backup and working copy stay in a private directory on the VPS. Output
contains counts and hashes, never player, payment or credential identifiers.
"""

from contextlib import closing
import hashlib
import importlib.util
import json
from pathlib import Path
import sqlite3
import subprocess
import sys


OLD_APPROVAL = 'cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43'
OLD_PINS = 'f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f'
OLD_CATALOG = 'af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84'
NEW_CATALOG = '7470cc0ffece1691f08bff797294a94563012240737e7b6f81c9a727b9b79a0c'


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def load_local_module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    if spec is None or spec.loader is None:
        raise RuntimeError('review_module_missing')
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


def assert_stopped():
    result = subprocess.run(['sc.exe', 'query', 'HOTRStaging'], capture_output=True,
                            text=True, timeout=10, check=True)
    if 'STOPPED' not in result.stdout or 'RUNNING' in result.stdout:
        raise RuntimeError('staging_service_must_be_stopped')


def preflight_live(manifest_path, hosted_backend):
    """Read a coherent in-memory snapshot while the service is running."""
    sys.path.insert(0, str(Path(hosted_backend)))
    from hotr_backend.sdk_schema125 import validate_sdk_database
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8-sig'))
    source = Path(manifest['dataDirectory']) / 'authority.sqlite3'
    with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as live, \
            closing(sqlite3.connect(':memory:')) as copy:
        live.backup(copy)
        validate_sdk_database(copy)
        pending = copy.execute("SELECT COUNT(*) FROM replay_operations WHERE state IN ('Pending','Running')").fetchone()[0]
        slot = copy.execute('SELECT operation_id,lease_token,lease_until FROM replay_worker_slot WHERE id=1').fetchone()
        if pending or slot != (None, None, 0):
            raise RuntimeError('replay_work_in_progress')
        return {'status': 'live_sdk125_preflight',
                'attemptsTotal': copy.execute('SELECT COUNT(*) FROM gameplay_attempts').fetchone()[0],
                'pendingReplayOperations': pending, 'workerSlotFree': True}


def rehearse_copy(source, backup, working, catalog, candidate, pins,
                  migration, audit_module, approval_hash=OLD_APPROVAL,
                  pins_hash=OLD_PINS):
    """Run the same file-backed transaction used by the VPS wrapper."""
    from hotr_backend.sdk_schema125 import validate_sdk_database
    from hotr_backend.operations import _objects

    source_sha = sha(source)
    with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as live:
        validate_sdk_database(live)
        original_digest = migration.logical_digest(live, [row[0] for row in live.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")])
        with closing(sqlite3.connect(backup)) as copy:
            live.backup(copy)
        with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as again:
            validate_sdk_database(again)
            if migration.logical_digest(again, [row[0] for row in again.execute(
                    "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]) != original_digest:
                raise RuntimeError('authority_changed_during_backup')
    if sha(source) != source_sha:
        raise RuntimeError('authority_file_changed_during_backup')
    with closing(sqlite3.connect(backup)) as copy:
        copy.execute('PRAGMA journal_mode=DELETE')
        validate_sdk_database(copy)
        audit = audit_module.audit(backup, catalog, candidate)
        with closing(sqlite3.connect(working)) as work:
            copy.backup(work)
    with closing(sqlite3.connect(working)) as work:
        work.execute('PRAGMA foreign_keys=ON')
        work.execute('PRAGMA synchronous=FULL')
        migrated = migration._rehearse_sdk125_history(
            work, approval_hash, pins_hash, pins,
            'hosted_stopped_disk_copy_migration_rehearsal')
    with closing(sqlite3.connect(working)) as work:
        work.execute('PRAGMA foreign_keys=ON')
        if (work.execute('SELECT version FROM schema_info').fetchall() != [(126,)]
                or _objects(work) != migration.expected_schema126()
                or work.execute('PRAGMA quick_check').fetchall() != [('ok',)]
                or work.execute('PRAGMA foreign_key_check').fetchone() is not None):
            raise RuntimeError('disk_migration_reopen_failed')
        rollback = migration._rollback_sdk125_history(
            work, original_digest, 'hosted_stopped_disk_copy_rollback_rehearsal')
    with closing(sqlite3.connect(working)) as work:
        validate_sdk_database(work)
    with closing(sqlite3.connect(backup)) as copy:
        validate_sdk_database(copy)
    with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as live:
        validate_sdk_database(live)
    if sha(source) != source_sha:
        raise RuntimeError('authority_file_changed_after_rehearsal')
    return audit, migrated, rollback, original_digest


def run(manifest_path, hosted_backend, shared_backend, archive, candidate, destination):
    manifest_path, hosted_backend, shared_backend, archive, candidate, destination = map(
        lambda item: Path(item).resolve(strict=True),
        (manifest_path, hosted_backend, shared_backend, archive, candidate, destination))
    if not str(destination).lower().startswith('c:\\programdata\\heartoftherain\\review275backup\\'):
        raise RuntimeError('private_backup_destination_required')
    if any(destination.iterdir()):
        raise RuntimeError('backup_destination_not_empty')
    assert_stopped()
    sys.path.insert(0, str(hosted_backend))
    from hotr_backend.replay_contract import ApprovedWorker

    migration = load_local_module('hotr_backend.campaign_history_migration271',
        shared_backend / 'hotr_backend' / 'campaign_history_migration271.py')
    audit_module = load_local_module('hotr_backend.campaign_history_audit247',
        shared_backend / 'hotr_backend' / 'campaign_history_audit247.py')
    manifest = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
    replay = manifest['replay']
    source = Path(manifest['dataDirectory']) / 'authority.sqlite3'
    catalog = hosted_backend / 'config' / 'levels.json'
    jobs = Path(manifest['dataDirectory']) / 'replay-jobs'
    if (not source.is_file() or not replay['enabled']
            or replay['approvalSHA256'] != OLD_APPROVAL
            or sha(catalog) != OLD_CATALOG or sha(candidate) != NEW_CATALOG):
        raise RuntimeError('hosted_authority_or_catalog_changed')
    current = ApprovedWorker(replay['bundle'], replay['approvalFile'], OLD_APPROVAL,
                             jobs, enabled=True)
    _, pins, pins_sha = current._verify_bundle()
    archived = ApprovedWorker(archive / 'Worker', archive / 'approval.json',
                              OLD_APPROVAL, jobs, enabled=True)
    _, archived_pins, archived_sha = archived._verify_bundle()
    archived_receipt = json.loads((archive / 'receipt.json').read_text(encoding='utf-8'))
    if (pins_sha != OLD_PINS or archived_sha != OLD_PINS or archived_pins != pins
            or archived_receipt.get('status') != 'verified_inactive_worker_archive'
            or archived_receipt.get('catalogSHA256') != OLD_CATALOG):
        raise RuntimeError('archived_worker_mismatch')

    backup = destination / 'authority-sdk125.sqlite3'
    working = destination / 'authority-working.sqlite3'
    audit, migrated, rollback, original_digest = rehearse_copy(
        source, backup, working, catalog, candidate, pins, migration, audit_module)
    result = {
        'status': 'hosted_stopped_copy_rehearsal_passed', 'schemaVersion': audit['schemaVersion'],
        'attemptsTotal': audit['attemptsTotal'], 'attemptsByState': audit['attemptsByState'],
        'attemptsByCatalog': audit['attemptsByCatalog'],
        'activeAttemptsByCatalog': audit['activeAttemptsByCatalog'],
        'pendingReplayOperations': audit['pendingReplayOperations'],
        'workerSlotOccupied': audit['workerSlotOccupied'],
        'replayLevelMismatches': audit['replayLevelMismatches'],
        'migrationCounts': {key: migrated[key] for key in
            ('attemptsTotal', 'replayProofBindings', 'futureLegacyRoutes', 'terminalNoReplay')},
        'originalDataDigest': original_digest,
        'migratedDataDigest': migrated['preservedDataDigest'],
        'rollbackDataDigest': rollback['preservedDataDigest'],
        'backupSHA256': sha(backup), 'oldApprovalSHA256': OLD_APPROVAL,
        'oldPinsSHA256': OLD_PINS, 'oldCatalogSHA256': OLD_CATALOG,
        'candidateCatalogSHA256': NEW_CATALOG,
        'authorityChanged': False, 'serviceRestarted': False,
        'catalogActivated': False, 'productionMigrationReady': False,
    }
    (destination / 'receipt.json').write_text(json.dumps(result, indent=2) + '\n', encoding='utf-8')
    return result


if __name__ == '__main__':
    if len(sys.argv) == 4 and sys.argv[1] == '--preflight':
        print(json.dumps(preflight_live(sys.argv[2], sys.argv[3]), indent=2, sort_keys=True))
        raise SystemExit(0)
    if len(sys.argv) != 7:
        raise SystemExit('manifest hosted_backend shared_backend archive candidate destination required')
    print(json.dumps(run(*sys.argv[1:]), indent=2, sort_keys=True))
