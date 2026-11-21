"""Stopped SDK125 migration rehearsal on fresh E: copies, never the authority.

This module is deliberately absent from API and service startup. Its source,
backup and working database must all be disposable files below the project's
.verification-cache. The caller is responsible for stopping every source writer.
"""

from contextlib import closing, contextmanager
import hashlib
import os
from pathlib import Path
import secrets
import sqlite3

from .campaign_history_migration271 import (
    _rehearse_sdk125_history, _rollback_sdk125_history,
    expected_schema126, logical_digest, need,
)
from .operations import _objects
from .sdk_schema125 import validate_sdk_database


_ROOT = Path(__file__).resolve().parents[2]
_CACHE = (_ROOT / '.verification-cache').resolve()


def _check_path(path):
    path = Path(path).resolve()
    need(path.drive.upper() == 'E:' and path.is_relative_to(_CACHE),
         'e_drive_disposable_copy_required')
    return path


def _digest(db):
    tables = [row[0] for row in db.execute("""SELECT name FROM sqlite_master
        WHERE type='table' AND name<>'schema_info' ORDER BY name""")]
    return logical_digest(db, tables)


def _file_sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def _validate126(db, expected_digest):
    need(db.execute('SELECT version FROM schema_info').fetchall() == [(126,)]
         and _objects(db) == expected_schema126(), 'disk_schema126_mismatch')
    need(db.execute('PRAGMA quick_check').fetchall() == [('ok',)]
         and db.execute('PRAGMA foreign_key_check').fetchone() is None,
         'disk_integrity_failed')
    need(_digest_excluding_binding(db) == expected_digest, 'disk_source_data_changed')
    need(db.execute('''SELECT COUNT(*) FROM gameplay_attempts''').fetchone()[0] ==
         db.execute('''SELECT COUNT(*) FROM campaign_attempt_version126''').fetchone()[0],
         'disk_binding_count_mismatch')


def _digest_excluding_binding(db):
    tables = [row[0] for row in db.execute("""SELECT name FROM sqlite_master
        WHERE type='table' AND name NOT IN ('schema_info','campaign_attempt_version126')
        ORDER BY name""")]
    return logical_digest(db, tables)


class DiskRehearsal:
    def __init__(self, source, backup, working, lock, nonce, source_digest, migrated):
        self.source, self.backup, self.working = source, backup, working
        self.lock, self.nonce = lock, nonce
        self.source_digest, self.migrated = source_digest, migrated
        self.identity = (working.stat().st_dev, working.stat().st_ino)
        self.rolled_back = False

    def _owner(self):
        need(self.lock.is_file() and self.lock.read_text(encoding='ascii') == self.nonce
             and self.working.is_file()
             and (self.working.stat().st_dev, self.working.stat().st_ino) == self.identity,
             'disk_rehearsal_owner_changed')

    def rollback_before_new_attempt(self):
        """Restore the working copy to SDK125 only while all old data is intact."""
        self._owner()
        need(not self.rolled_back, 'disk_rehearsal_already_rolled_back')
        with closing(sqlite3.connect(self.working)) as db:
            db.execute('PRAGMA foreign_keys=ON')
            db.execute('PRAGMA synchronous=FULL')
            need(db.execute("SELECT 1 FROM campaign_attempt_version126 WHERE provenance='new_reservation' LIMIT 1").fetchone() is None,
                 'rollback_new_attempts_present')
            _validate126(db, self.source_digest)
            result = _rollback_sdk125_history(db, self.source_digest,
                                               'stopped_disk_copy_rollback_rehearsal')
        with closing(sqlite3.connect(self.working.as_uri() + '?mode=ro', uri=True)) as db:
            validate_sdk_database(db)
            need(_digest(db) == self.source_digest, 'disk_rollback_data_mismatch')
        self.rolled_back = True
        return result


@contextmanager
def open_stopped_disk_rehearsal(source_path, backup_path, working_path,
                                approval_sha256, pins_sha256, pins):
    """Backup, migrate and validate a *copy* under E:; hold a nonce lock.

    All three paths must be distinct. Backup and working paths must be absent.
    The source is a stopped local fixture, never a live authority or VPS file.
    """
    source, backup, working = map(_check_path, (source_path, backup_path, working_path))
    need(len({source, backup, working}) == 3 and source.is_file()
         and not backup.exists() and not working.exists()
         and backup.parent == working.parent and backup.parent.is_dir(),
         'disk_rehearsal_paths_invalid')
    lock = backup.parent / '.campaign-disk-rehearsal274.lock'
    nonce = secrets.token_hex(32)
    fd = os.open(lock, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
    try:
        with os.fdopen(fd, 'w', encoding='ascii') as stream:
            stream.write(nonce)
            stream.flush()
            os.fsync(stream.fileno())
        # The source is opened read-only. Never checkpoint or mutate it here.
        with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as original:
            validate_sdk_database(original)
            source_digest = _digest(original)
            source_sha = _file_sha(source)
            with closing(sqlite3.connect(backup)) as archived:
                original.backup(archived)
            need(_digest(original) == source_digest and _file_sha(source) == source_sha,
                 'source_changed_during_backup')
        with closing(sqlite3.connect(backup)) as archived:
            validate_sdk_database(archived)
            need(_digest(archived) == source_digest, 'backup_data_mismatch')
            with closing(sqlite3.connect(working)) as work:
                archived.backup(work)
        with closing(sqlite3.connect(working)) as work:
            work.execute('PRAGMA foreign_keys=ON')
            work.execute('PRAGMA synchronous=FULL')
            need(_digest(work) == source_digest, 'working_copy_data_mismatch')
            migrated = _rehearse_sdk125_history(work, approval_sha256, pins_sha256,
                                                 pins, 'stopped_disk_copy_migration_rehearsal')
        with closing(sqlite3.connect(working.as_uri() + '?mode=ro', uri=True)) as checked:
            _validate126(checked, source_digest)
        with closing(sqlite3.connect(backup.as_uri() + '?mode=ro', uri=True)) as checked:
            validate_sdk_database(checked)
            need(_digest(checked) == source_digest, 'backup_changed')
        with closing(sqlite3.connect(source.as_uri() + '?mode=ro', uri=True)) as checked:
            validate_sdk_database(checked)
            need(_digest(checked) == source_digest, 'source_changed_after_migration')
        need(_file_sha(source) == source_sha, 'source_file_changed')
        yield DiskRehearsal(source, backup, working, lock, nonce, source_digest, migrated)
    finally:
        if lock.is_file() and lock.read_text(encoding='ascii') == nonce:
            lock.unlink()
