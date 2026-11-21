"""History rehearsal keeps closed and active unpinned attempts distinct."""

from contextlib import closing
import hashlib
import json
from pathlib import Path
import sqlite3
import tempfile
import unittest

from hotr_backend.campaign_history_migration271 import (HistoryMigrationError,
    rehearse_sdk125_history, rollback_memory_rehearsal)
from hotr_backend.storage import Database
from hotr_backend.wallet_schemas import LevelCatalog


APPROVAL = "a" * 64
PINS = "b" * 64
ROOT = Path(__file__).resolve().parents[2]
TEST_TEMP = ROOT / '.verification-cache/BackendCampaignTests'
LEVELS = LevelCatalog.model_validate_json((ROOT / "Backend/config/levels.json").read_bytes()).levels
PINSET = {"levels": [{"level": row.level, "sha256": row.configHash, "moves": row.moves} for row in LEVELS]}


class Migration271Tests(unittest.TestCase):
    def setUp(self):
        TEST_TEMP.mkdir(parents=True, exist_ok=True)
        self.folder = tempfile.TemporaryDirectory(prefix="hotr-migration271-", dir=TEST_TEMP)
        self.addCleanup(self.folder.cleanup)
        self.path = Path(self.folder.name) / "authority.sqlite3"
        Database(self.path, _sdk_commerce125=True)
        level = LEVELS[0]
        with closing(sqlite3.connect(self.path)) as db, db:
            for player in ("p1", "p2", "p3"):
                db.execute("INSERT INTO players(id,reward_totals,created_at) VALUES(?,?,0)", (player, "{}"))
                db.execute("INSERT INTO wallets(player_id,initialized,balances) VALUES(?,1,?)",
                           (player, "[1250,0,0,0,0,0,0,0,0,0,5]"))
            db.execute("""INSERT INTO wallet_ledger(id,player_id,origin,delta_json,revision,created_at)
                VALUES('receipt-fixture','p1','fixture','[]',1,0)""")
            for attempt, player, state in (("1" * 32, "p1", "Won"), ("2" * 32, "p2", "Lost"),
                                           ("3" * 32, "p3", "Started")):
                db.execute("""INSERT INTO gameplay_attempts
                    (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                    VALUES(?,?,?,?,1,'[0,0,0,0]',?,?,0,0)""",
                    (attempt, player, 1, level.configHash, level.moves, state))
            db.execute("""INSERT INTO replay_attempts
                (attempt_id,player_id,start_receipt_id,pins_sha,level_sha,frozen_json,moves,updated_at)
                VALUES(?,?,?,?,?,'{}',?,0)""",
                ("1" * 32, "p1", "receipt-fixture", PINS, level.configHash, level.moves))
            db.execute("""INSERT INTO replay_operations
                (id,attempt_id,player_id,command_id,kind,request_hash,request_json,state,
                 base_revision,result_json,created_at,updated_at)
                VALUES(?,?,?,?,?,'hash','{}','Committed',0,?,0,0)""",
                ("o" * 32, "1" * 32, "p1", "c" * 32, "Verify",
                 json.dumps({"execution": {"approvalSHA256": APPROVAL}})))
            db.execute("""INSERT INTO commerce_orders
                (id,player_id,catalog_version,internal_product,store_product,app_id,sandbox,
                 amount_minor,currency,coins,binding,created_at,updated_at,verification_mode,
                 sdk_purchase_type,sdk_product_type,sdk_last_status,sdk_reported_at)
                VALUES('order-fixture','p2','v','coins','sku',1,1,99,'RUB',1000,'binding',0,0,
                       'sdk_client_reported','one_time','consumable','paid',123)""")

    def copy_to_memory(self):
        db = sqlite3.connect(":memory:")
        with closing(sqlite3.connect(self.path)) as source:
            source.backup(db)
        return db

    def test_copy_migrates_three_provenance_types_and_preserves_commerce(self):
        source_hash = hashlib.sha256(self.path.read_bytes()).hexdigest()
        with closing(self.copy_to_memory()) as db:
            result = rehearse_sdk125_history(db, APPROVAL, PINS, PINSET)
            self.assertEqual((result["replayProofBindings"], result["futureLegacyRoutes"],
                              result["terminalNoReplay"]), (1, 1, 1))
            self.assertEqual(result["originalDataDigest"], result["preservedDataDigest"])
            self.assertFalse(result["migrationReady"])
            self.assertEqual(dict(db.execute("SELECT provenance,COUNT(*) FROM campaign_attempt_version126 GROUP BY provenance")),
                             {"replay_proof": 1, "future_legacy_route": 1, "terminal_no_replay": 1})
            self.assertEqual(db.execute("SELECT sdk_last_status FROM commerce_orders").fetchone()[0], "paid")
            with self.assertRaises(sqlite3.IntegrityError):
                db.execute("UPDATE campaign_attempt_version126 SET initial_moves=1 WHERE attempt_id=?", ("1" * 32,))
            with self.assertRaises(sqlite3.IntegrityError):
                db.execute("DELETE FROM campaign_attempt_version126 WHERE attempt_id=?", ("1" * 32,))
            db.rollback()
            rollback = rollback_memory_rehearsal(db, result["originalDataDigest"])
            self.assertEqual(rollback["copySchemaVersion"], 125)
            self.assertIsNone(db.execute("SELECT 1 FROM sqlite_master WHERE name='campaign_attempt_version126'").fetchone())
            self.assertEqual(db.execute("SELECT sdk_last_status FROM commerce_orders").fetchone()[0], "paid")
        self.assertEqual(hashlib.sha256(self.path.read_bytes()).hexdigest(), source_hash)

    def test_wrong_execution_approval_fails_without_schema_change(self):
        with closing(self.copy_to_memory()) as db:
            db.execute("UPDATE replay_operations SET result_json=?",
                       (json.dumps({"execution": {"approvalSHA256": "f" * 64}}),))
            with self.assertRaisesRegex(HistoryMigrationError, "replay_execution_approval_mismatch"):
                rehearse_sdk125_history(db, APPROVAL, PINS, PINSET)
            self.assertEqual(db.execute("SELECT version FROM schema_info").fetchone()[0], 125)
            self.assertIsNone(db.execute("SELECT 1 FROM sqlite_master WHERE name='campaign_attempt_version126'").fetchone())

    def test_rollback_refuses_wrong_digest_without_dropping_bindings(self):
        with closing(self.copy_to_memory()) as db:
            rehearse_sdk125_history(db, APPROVAL, PINS, PINSET)
            with self.assertRaisesRegex(HistoryMigrationError, "rollback_source_data_changed"):
                rollback_memory_rehearsal(db, "f" * 64)
            self.assertEqual(db.execute("SELECT version FROM schema_info").fetchone()[0], 126)
            self.assertEqual(db.execute("SELECT COUNT(*) FROM campaign_attempt_version126").fetchone()[0], 3)


if __name__ == "__main__":
    unittest.main()
