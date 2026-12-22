"""SQLite file-backed migration and rollback on disposable F: SDK125 copies."""

from contextlib import closing
import hashlib
import sqlite3
import unittest
from unittest import mock

from hotr_backend.campaign_disk_rehearsal274 import open_stopped_disk_rehearsal
from hotr_backend.campaign_history_migration271 import HistoryMigrationError
from hotr_backend.storage import Database
from tests import test_campaign_history_migration271 as fixture


class DiskRehearsal274Tests(unittest.TestCase):
    def setUp(self):
        self.seed = fixture.Migration271Tests('test_copy_migrates_three_provenance_types_and_preserves_commerce')
        self.seed.setUp()
        self.addCleanup(self.seed.doCleanups)
        self.source = self.seed.path
        self.backup = self.source.parent / 'sdk125-backup.sqlite3'
        self.working = self.source.parent / 'sdk126-working.sqlite3'

    def open(self):
        return open_stopped_disk_rehearsal(self.source, self.backup, self.working,
                                            fixture.APPROVAL, fixture.PINS, fixture.PINSET)

    def test_file_backup_migration_reopen_and_pretraffic_rollback(self):
        source_sha = hashlib.sha256(self.source.read_bytes()).hexdigest()
        with self.open() as run:
            self.assertEqual(run.migrated['attemptsTotal'], 3)
            self.assertEqual((run.migrated['replayProofBindings'], run.migrated['futureLegacyRoutes'],
                              run.migrated['terminalNoReplay']), (1, 1, 1))
            Database(self.working, _sdk_commerce125=True, _campaign_versioned126=True)
            with closing(sqlite3.connect(self.working)) as db:
                self.assertEqual(db.execute('SELECT sdk_last_status FROM commerce_orders').fetchone()[0], 'paid')
                self.assertEqual(db.execute('SELECT COUNT(*) FROM campaign_attempt_version126').fetchone()[0], 3)
            result = run.rollback_before_new_attempt()
            self.assertEqual(result['copySchemaVersion'], 125)
            Database(self.working, _sdk_commerce125=True)
            with self.assertRaisesRegex(HistoryMigrationError, 'disk_rehearsal_already_rolled_back'):
                run.rollback_before_new_attempt()
        Database(self.backup, _sdk_commerce125=True)
        self.assertEqual(hashlib.sha256(self.source.read_bytes()).hexdigest(), source_sha)
        self.assertFalse((self.source.parent / '.campaign-disk-rehearsal274.lock').exists())

    def test_postcutover_reservation_refuses_rollback_and_keeps_binding(self):
        with self.open() as run:
            level = fixture.LEVELS[0]
            attempt = '4' * 32
            with closing(sqlite3.connect(self.working)) as db:
                db.execute('PRAGMA foreign_keys=ON')
                db.execute('''INSERT INTO gameplay_attempts
                    (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                    VALUES(?, 'p1', 1, ?, 1, '[0,0,0,0]', ?, 'Reserved',0,0)''',
                    (attempt, level.configHash, level.moves))
                db.execute('''INSERT INTO campaign_attempt_version126 VALUES(?,?,?,?,?,?,?)''',
                    (attempt, 'new_reservation', fixture.APPROVAL, fixture.PINS,
                     1, level.configHash, level.moves))
                db.commit()
            with self.assertRaisesRegex(HistoryMigrationError, 'rollback_new_attempts_present'):
                run.rollback_before_new_attempt()
            with closing(sqlite3.connect(self.working)) as db:
                self.assertEqual(db.execute('SELECT version FROM schema_info').fetchone()[0], 126)
                self.assertEqual(db.execute('SELECT provenance FROM campaign_attempt_version126 WHERE attempt_id=?',
                                            (attempt,)).fetchone()[0], 'new_reservation')
        Database(self.backup, _sdk_commerce125=True)

    def test_failed_postddl_validation_rolls_back_disk_transaction(self):
        source_sha = hashlib.sha256(self.source.read_bytes()).hexdigest()
        with mock.patch('hotr_backend.campaign_history_migration271.expected_schema126', return_value=()):
            with self.assertRaisesRegex(HistoryMigrationError, 'schema126_mismatch'):
                with self.open():
                    self.fail('post-DDL validation must abort migration')
        Database(self.working, _sdk_commerce125=True)
        with closing(sqlite3.connect(self.working)) as db:
            self.assertIsNone(db.execute("SELECT 1 FROM sqlite_master WHERE name='campaign_attempt_version126'").fetchone())
        self.assertEqual(hashlib.sha256(self.source.read_bytes()).hexdigest(), source_sha)
        self.assertFalse((self.source.parent / '.campaign-disk-rehearsal274.lock').exists())

    def test_mismatched_worker_proof_fails_without_migrating_disk_copy(self):
        with self.assertRaisesRegex(HistoryMigrationError, 'replay_execution_approval_mismatch'):
            with open_stopped_disk_rehearsal(self.source, self.backup, self.working,
                                              'f' * 64, fixture.PINS, fixture.PINSET):
                self.fail('proof mismatch must abort migration')
        Database(self.backup, _sdk_commerce125=True)
        Database(self.working, _sdk_commerce125=True)

    def test_rollback_refuses_modified_old_data(self):
        with self.open() as run:
            with closing(sqlite3.connect(self.working)) as db:
                db.execute("UPDATE commerce_orders SET sdk_last_status='cancelled' WHERE id='order-fixture'")
                db.commit()
            with self.assertRaisesRegex(HistoryMigrationError, 'disk_source_data_changed'):
                run.rollback_before_new_attempt()
            with closing(sqlite3.connect(self.working)) as db:
                self.assertEqual(db.execute('SELECT version FROM schema_info').fetchone()[0], 126)

    def test_exclusive_rehearsal_lock_and_path_guard(self):
        with self.open():
            with self.assertRaises(FileExistsError):
                with open_stopped_disk_rehearsal(self.source,
                        self.source.parent / 'second-backup.sqlite3',
                        self.source.parent / 'second-working.sqlite3',
                        fixture.APPROVAL, fixture.PINS, fixture.PINSET):
                    self.fail('second rehearsal must not own the directory')
        for outside in ('C:/outside.sqlite3', fixture.ROOT / 'outside.sqlite3'):
            with self.subTest(source=outside), self.assertRaisesRegex(
                    HistoryMigrationError, 'f_drive_disposable_copy_required'):
                with open_stopped_disk_rehearsal(outside,
                        self.source.parent / 'third-backup.sqlite3',
                        self.source.parent / 'third-working.sqlite3',
                        fixture.APPROVAL, fixture.PINS, fixture.PINSET):
                    self.fail('source outside the F: verification cache must be rejected')


if __name__ == '__main__':
    unittest.main()
