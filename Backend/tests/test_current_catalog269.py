"""Review-only catalog pins and old/new attempt separation."""

import hashlib
import json
from contextlib import closing
from pathlib import Path
import shutil
import sqlite3
import sys
import tempfile
import unittest

from hotr_backend.campaign_history_audit247 import audit
from hotr_backend.storage import Database
from hotr_backend.wallet_schemas import LevelCatalog


ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Verification/Tools/Review269"))
from build_current_catalog import prepare  # noqa: E402


ACTIVE = ROOT / "Backend/config/levels.json"
DRAFT = ROOT / "Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json"
# Both catalogs are immutable historical pins, rather than today's Unity metadata.
LATER_DRAFT = ROOT / "Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json"
ARCHIVES = ROOT / "Unity/Assets/HeartOfTheRain/Resources"


class CurrentCatalog269Tests(unittest.TestCase):
    def test_all_pins_match_current_unity_bytes_without_changing_active(self):
        unchanged = {path: path.read_bytes() for path in (ACTIVE, DRAFT, LATER_DRAFT)}
        draft, report = prepare()
        parsed = LevelCatalog.model_validate(draft)
        active = LevelCatalog.model_validate_json(unchanged[ACTIVE])
        changed = []
        for row in parsed.levels:
            source = ROOT / row.source
            level = json.loads(source.read_text(encoding="utf-8"))
            digest = hashlib.sha256(source.read_bytes()).hexdigest()
            self.assertEqual((row.sourceSHA256, row.configHash), (digest, digest))
            self.assertEqual((row.moves, row.tileSeed, row.goals),
                             (level["movesProposal"], level["tileSeed"], level["goals"]))
            if digest != active.levels[row.level - 1].sourceSHA256:
                changed.append(row.level)
        self.assertEqual(report["changedLevels"], changed)
        self.assertEqual(hashlib.sha256(ACTIVE.read_bytes()).hexdigest(),
                         report["activeCatalogSHA256"])
        self.assertEqual([row.level for row in parsed.levels], list(range(1, 51)))
        for path, before in unchanged.items():
            self.assertEqual(path.read_bytes(), before, path.name)

    def test_historical_269_and_293_pins_resolve_exact_current_or_archived_bytes(self):
        archived = {(p.name, hashlib.sha256(p.read_bytes()).hexdigest()): p
                    for p in ARCHIVES.glob("HOTR_LegacyLevels*/C01_L*.json")}
        for catalog in (DRAFT, LATER_DRAFT):
            for row in LevelCatalog.model_validate_json(catalog.read_bytes()).levels:
                with self.subTest(catalog=catalog.parent.name, level=row.level):
                    source = ROOT / row.source
                    if hashlib.sha256(source.read_bytes()).hexdigest() != row.sourceSHA256:
                        source = archived.get((source.name, row.sourceSHA256))
                    self.assertIsNotNone(source, "Exact historical level bytes are missing")
                    self.assertEqual(hashlib.sha256(source.read_bytes()).hexdigest(), row.configHash)
                    level = json.loads(source.read_text(encoding="utf-8-sig"))
                    self.assertEqual((row.moves, row.tileSeed, row.goals),
                                     (level["movesProposal"], level["tileSeed"], level["goals"]))

    def copy_campaign(self, folder):
        root = Path(folder)
        target = root / "Backend/config"
        target.mkdir(parents=True)
        shutil.copy2(ACTIVE, target / "levels.json")
        levels = root / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
        levels.mkdir(parents=True)
        for number in range(1, 51):
            name = f"C01_L{number:03}.json"
            shutil.copy2(ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels" / name,
                         levels / name)
        return root, levels

    def test_invalid_dimensions_and_cells_cannot_be_pinned(self):
        with tempfile.TemporaryDirectory() as folder:
            root, levels = self.copy_campaign(folder)
            source = levels / "C01_L045.json"
            original = json.loads(source.read_text(encoding="utf-8-sig"))
            for field in ("columns", "rows"):
                for value in (2, 16, True, 8.5, "9", None):
                    with self.subTest(field=field, value=value):
                        invalid = dict(original, **{field: value})
                        source.write_text(json.dumps(invalid), encoding="utf-8")
                        with self.assertRaisesRegex(ValueError, "L45: invalid identity or geometry"):
                            prepare(root)
            cells = original["activeCells"]
            invalid_masks = ([], cells + [cells[0]],
                             cells + [{"x": original["columns"], "y": 0}],
                             cells + [{"x": 0, "y": original["rows"]}],
                             cells + [{"x": -1, "y": 0}],
                             [{"x": True, "y": 0}] + cells)
            for mask in invalid_masks:
                with self.subTest(mask=mask[-1:] if mask else mask):
                    source.write_text(json.dumps(dict(original, activeCells=mask)), encoding="utf-8")
                    with self.assertRaisesRegex(ValueError, "L45: invalid active cells"):
                        prepare(root)

    def test_invalid_floor_goal_cannot_be_pinned(self):
        with tempfile.TemporaryDirectory() as folder:
            root, levels = self.copy_campaign(folder)
            level6 = levels / "C01_L006.json"
            data = json.loads(level6.read_text(encoding="utf-8"))
            next(goal for goal in data["goals"] if goal["family"] == "floor")["count"] -= 1
            level6.write_text(json.dumps(data), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "L6: covered floor goal mismatch"):
                prepare(root)

    def test_old_and_new_level6_attempts_remain_distinct(self):
        old = LevelCatalog.model_validate_json(ACTIVE.read_bytes()).levels[5]
        new = LevelCatalog.model_validate_json(DRAFT.read_bytes()).levels[5]
        self.assertNotEqual((old.configHash, old.moves), (new.configHash, new.moves))
        with tempfile.TemporaryDirectory() as folder:
            source, backup = Path(folder) / "source.sqlite3", Path(folder) / "backup.sqlite3"
            Database(source)
            with closing(sqlite3.connect(source)) as db, db:
                for index, row in enumerate((old, new), 1):
                    player = f"player{index}"
                    db.execute("INSERT INTO players(id,reward_totals,created_at) VALUES(?,?,0)",
                               (player, "{}"))
                    db.execute("INSERT INTO wallets(player_id,initialized,balances) VALUES(?,1,?)",
                               (player, "[1250,0,0,0,0,0,0,0,0,0,5]"))
                    db.execute("""INSERT INTO gameplay_attempts
                        (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                        VALUES(?,?,?,?,1,'[0,0,0,0]',?,'Started',0,0)""",
                        (str(index) * 32, player, 6, row.configHash, row.moves))
            with closing(sqlite3.connect(source)) as db, closing(sqlite3.connect(backup)) as dst:
                db.backup(dst)
            result = audit(backup, ACTIVE, DRAFT)
            self.assertEqual(result["attemptsByCatalog"]["active_only"], 1)
            self.assertEqual(result["attemptsByCatalog"]["candidate_only"], 1)
            self.assertEqual(result["activeAttemptsByCatalog"]["active_only"], 1)
            self.assertEqual(result["activeAttemptsByCatalog"]["candidate_only"], 1)
            self.assertIn("historical_worker_provenance_required", result["blockers"])
            self.assertFalse(result["migrationReady"])


if __name__ == "__main__":
    unittest.main()
