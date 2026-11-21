"""The operator inventory must remain read-only and fail closed on history gaps."""

import hashlib
from contextlib import closing
import sqlite3
import tempfile
import unittest
from pathlib import Path

from hotr_backend.campaign_history_audit247 import HistoryAuditError, audit
from hotr_backend.staging_versioned_replay117 import STAGING_BINDINGS_DDL
from hotr_backend.storage import Database
from hotr_backend.wallet_schemas import LevelCatalog


ROOT = Path(__file__).resolve().parents[2]
OLD = ROOT / 'Backend/config/levels.json'
NEW = ROOT / 'Verification/Campaign/MatchAdaptation245/ServerLevelCatalog.DRAFT.json'


class CampaignHistoryAudit247Tests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory(prefix='hotr-history247-')
        self.addCleanup(self.directory.cleanup)
        self.path = Path(self.directory.name)
        self.source = self.path / 'source.sqlite3'
        self.snapshot = self.path / 'snapshot.sqlite3'
        Database(self.source)
        self.catalog = LevelCatalog.model_validate_json(OLD.read_bytes())

    def backup(self):
        with closing(sqlite3.connect(self.source)) as source, closing(sqlite3.connect(self.snapshot)) as target:
            source.backup(target)
        return hashlib.sha256(self.snapshot.read_bytes()).hexdigest()

    def add_attempt(self, digest=None, moves=None, *, state='Started', player='p1'):
        level = self.catalog.levels[0]
        with closing(sqlite3.connect(self.source)) as db, db:
            db.execute('INSERT INTO players(id,reward_totals,created_at) VALUES(?,?,0)', (player, '{}'))
            db.execute('INSERT INTO wallets(player_id,initialized,balances) VALUES(?,1,?)', (player, '[1250,0,0,0,0,0,0,0,0,0,5]'))
            db.execute('''INSERT INTO gameplay_attempts
                (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                VALUES(?,?,?,?,1,'[0,0,0,0]',?,?,0,0)''',
                ('a' * 32 if player == 'p1' else 'b' * 32, player, 1,
                 digest or level.configHash, moves or level.moves, state))

    def test_empty_schema15_snapshot_is_read_only_and_not_activation_proof(self):
        digest = self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['schemaVersion'], 15)
        self.assertEqual(result['attemptsTotal'], 0)
        self.assertFalse(result['migrationReady'])
        self.assertFalse(result['historicalWorkerProvenanceVerified'])
        self.assertEqual(hashlib.sha256(self.snapshot.read_bytes()).hexdigest(), digest)
        self.assertFalse(Path(str(self.snapshot) + '-wal').exists())

    def test_active_legacy_attempt_requires_worker_provenance(self):
        self.add_attempt()
        self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['attemptsByCatalog']['active_only'], 1)
        self.assertEqual(result['activeAttemptsByCatalog']['active_only'], 1)
        self.assertEqual(result['unboundAttempts'], 1)
        self.assertIn('historical_worker_provenance_required', result['blockers'])

    def test_unrecognized_hash_is_reported_without_exposing_attempt_id(self):
        self.add_attempt(digest='f' * 64)
        self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['attemptsByCatalog']['unknown'], 1)
        self.assertIn('unknown_level_definitions', result['blockers'])
        self.assertNotIn('a' * 32, str(result))

    def test_candidate_attempt_is_separated_from_old_catalog(self):
        candidate = LevelCatalog.model_validate_json(NEW.read_bytes()).levels[0]
        self.add_attempt(digest=candidate.configHash, moves=candidate.moves)
        self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['attemptsByCatalog']['candidate_only'], 1)
        self.assertEqual(result['attemptsByCatalog']['active_only'], 0)
        self.assertFalse(result['migrationReady'])

    def test_occupied_worker_slot_is_a_cutover_blocker(self):
        with closing(sqlite3.connect(self.source)) as db, db:
            db.execute("UPDATE replay_worker_slot SET lease_token='held',lease_until=123 WHERE id=1")
        self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertTrue(result['workerSlotOccupied'])
        self.assertIn('unfinished_replay_work', result['blockers'])

    def test_schema16_missing_binding_is_not_inferred(self):
        self.add_attempt()
        with closing(sqlite3.connect(self.source)) as db, db:
            db.executescript(STAGING_BINDINGS_DDL)
            db.execute('UPDATE schema_info SET version=16')
        self.backup()
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['schemaVersion'], 16)
        self.assertEqual(result['unboundAttempts'], 1)
        self.assertEqual(result['boundAttempts'], 0)

    def test_live_database_sidecar_is_refused(self):
        self.backup()
        sidecar = Path(str(self.snapshot) + '-wal')
        sidecar.touch()
        with self.assertRaisesRegex(HistoryAuditError, 'standalone_snapshot_required'):
            audit(self.snapshot, OLD, NEW)

    def test_sdk125_snapshot_is_supported_without_commerce_payloads(self):
        sdk_source = self.path / 'sdk.sqlite3'
        Database(sdk_source, _sdk_commerce125=True)
        with closing(sqlite3.connect(sdk_source)) as source, closing(sqlite3.connect(self.snapshot)) as target:
            source.backup(target)
        result = audit(self.snapshot, OLD, NEW)
        self.assertEqual(result['schemaVersion'], 125)
        self.assertFalse(result['migrationReady'])


if __name__ == '__main__':
    unittest.main()
