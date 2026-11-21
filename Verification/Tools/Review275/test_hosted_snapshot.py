"""The VPS helper's actual disk-copy transaction on disposable E: fixtures."""

from contextlib import closing
import hashlib
import importlib.util
import json
from pathlib import Path
import sqlite3
import unittest
from unittest import mock

from hotr_backend import campaign_history_audit247 as audit_module
from hotr_backend import campaign_history_migration271 as migration
from hotr_backend.storage import Database
from tests import test_campaign_history_migration271 as fixture


SCRIPT = Path(__file__).with_name('hosted_snapshot.py')
SPEC = importlib.util.spec_from_file_location('review275_hosted_snapshot', SCRIPT)
hosted = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(hosted)
ROOT = Path(__file__).resolve().parents[3]
CATALOG = ROOT / 'Backend/config/levels.json'


class HostedCopy275Tests(unittest.TestCase):
    def setUp(self):
        self.seed = fixture.Migration271Tests('test_copy_migrates_three_provenance_types_and_preserves_commerce')
        self.seed.setUp()
        self.addCleanup(self.seed.doCleanups)
        self.source = self.seed.path
        self.backup = self.source.parent / 'hosted-backup.sqlite3'
        self.working = self.source.parent / 'hosted-working.sqlite3'

    def rehearse(self):
        return hosted.rehearse_copy(self.source, self.backup, self.working,
            CATALOG, CATALOG, fixture.PINSET, migration, audit_module,
            fixture.APPROVAL, fixture.PINS)

    def test_aggregate_audit_and_full_disk_cycle_preserve_source(self):
        before = hashlib.sha256(self.source.read_bytes()).hexdigest()
        audit, migrated, rollback, digest = self.rehearse()
        self.assertEqual(audit['attemptsTotal'], 3)
        self.assertEqual((migrated['replayProofBindings'], migrated['futureLegacyRoutes'],
                          migrated['terminalNoReplay']), (1, 1, 1))
        self.assertEqual((migrated['originalDataDigest'], migrated['preservedDataDigest'],
                          rollback['preservedDataDigest']), (digest, digest, digest))
        Database(self.backup, _sdk_commerce125=True)
        Database(self.working, _sdk_commerce125=True)
        self.assertEqual(hashlib.sha256(self.source.read_bytes()).hexdigest(), before)
        with closing(sqlite3.connect(self.working)) as db:
            self.assertEqual(db.execute('SELECT sdk_last_status FROM commerce_orders').fetchone()[0], 'paid')

    def test_wrong_historical_worker_proof_keeps_backup_and_working_at_125(self):
        with self.assertRaisesRegex(migration.HistoryMigrationError,
                                    'replay_execution_approval_mismatch'):
            hosted.rehearse_copy(self.source, self.backup, self.working,
                CATALOG, CATALOG, fixture.PINSET, migration, audit_module,
                'f' * 64, fixture.PINS)
        Database(self.backup, _sdk_commerce125=True)
        Database(self.working, _sdk_commerce125=True)

    def test_service_query_requires_stopped_state(self):
        with mock.patch.object(hosted.subprocess, 'run') as query:
            query.return_value.stdout = 'STATE : 4 RUNNING'
            with self.assertRaisesRegex(RuntimeError, 'staging_service_must_be_stopped'):
                hosted.assert_stopped()
            query.return_value.stdout = 'STATE : 1 STOPPED'
            hosted.assert_stopped()

    def test_live_preflight_uses_snapshot_and_refuses_pending_replay(self):
        manifest = self.source.parent / 'fixture-manifest.json'
        manifest.write_text(json.dumps({'dataDirectory': str(self.source.parent)}), encoding='utf-8')
        result = hosted.preflight_live(manifest, ROOT / 'Backend')
        self.assertEqual((result['attemptsTotal'], result['pendingReplayOperations']), (3, 0))
        with closing(sqlite3.connect(self.source)) as db:
            db.execute("UPDATE replay_operations SET state='Pending' WHERE id=?", ('o' * 32,))
            db.commit()
        with self.assertRaisesRegex(RuntimeError, 'replay_work_in_progress'):
            hosted.preflight_live(manifest, ROOT / 'Backend')


if __name__ == '__main__':
    unittest.main()
