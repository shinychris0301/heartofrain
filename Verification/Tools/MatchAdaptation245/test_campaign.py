"""Contracts for the staged first-session campaign, not a human playtest."""

from __future__ import annotations

import hashlib
import json
import unittest
from pathlib import Path

from build_campaign import MOVES, OUTPUT, ROOT, SOURCE, tile_matches


class MatchAdaptationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.levels = [
            json.loads((OUTPUT / f"C01_L{i:03d}.json").read_text(encoding="utf-8-sig"))
            for i in range(1, 51)
        ]

    def test_early_goals_follow_one_mechanic_then_combinations(self) -> None:
        bands = {
            1: {"crate"}, 2: {"crate"}, 3: {"crate"},
            4: {"moss"}, 5: {"moss"}, 6: {"crate", "moss"},
            7: {"stone"}, 8: {"crate", "stone"},
            9: {"moss", "stone"}, 10: {"crate", "pail"},
            11: {"crate", "pail"},
        }
        for number, expected in bands.items():
            with self.subTest(level=number):
                level = self.levels[number - 1]
                self.assertEqual({g["family"] for g in level["goals"]}, expected)
                self.assertEqual({o["family"] for o in level["obstacles"]}, expected)
                self.assertEqual(level["movesProposal"], MOVES[number - 1])
        self.assertEqual(self.levels[0]["introducedFamilies"], ["crate"])
        self.assertEqual(self.levels[3]["introducedFamilies"], ["moss"])
        self.assertEqual(self.levels[3]["introduces"], "moss")

    def test_openings_are_filled_match_free_and_keep_original_masks(self) -> None:
        allowed = {
            "revision", "movesProposal", "obstacles", "initialTiles", "goals",
            "targetTypeCount", "targetTypeLimit", "familiesPresent", "formations",
            "objectivePolicy", "metrics", "validation", "introducedFamilies", "introduces",
        }
        for number in range(1, 16):
            with self.subTest(level=number):
                level = self.levels[number - 1]
                previous = json.loads((SOURCE / f"C01_L{number:03d}.json").read_text())
                changed = {key for key in level.keys() | previous.keys() if level.get(key) != previous.get(key)}
                self.assertFalse(changed - allowed, f"Unapproved fields changed: {changed - allowed}")
                self.assertEqual(level["activeCells"], previous["activeCells"])
                self.assertEqual(level["tileSeed"], previous["tileSeed"])
                active = {(cell["x"], cell["y"]) for cell in level["activeCells"]}
                tiles = {(tile["x"], tile["y"]): tile["color"] for tile in level["initialTiles"]}
                blockers = {(o["x"], o["y"]) for o in level["obstacles"]}
                self.assertEqual(set(tiles) | blockers, active)
                self.assertFalse(set(tiles) & blockers)
                self.assertEqual(len(tiles) + len(blockers), len(active))
                for (x, y), color in tiles.items():
                    self.assertFalse(tile_matches(tiles, x, y, color))

    def test_draft_catalog_matches_every_candidate_byte(self) -> None:
        catalog = json.loads((OUTPUT.parent / "ServerLevelCatalog.DRAFT.json").read_text())
        self.assertEqual(len(catalog["levels"]), 50)
        for number, row in enumerate(catalog["levels"], 1):
            with self.subTest(level=number):
                payload = (ROOT / row["source"]).read_bytes()
                level = self.levels[number - 1]
                self.assertEqual(hashlib.sha256(payload).hexdigest(), row["configHash"])
                self.assertEqual(row["sourceSHA256"], row["configHash"])
                self.assertEqual(row["goals"], level["goals"])
                self.assertEqual(row["moves"], level["movesProposal"])

    def test_active_early_levels_and_retained_attempt_versions(self) -> None:
        active = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
        legacy = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117"
        for number in range(1, 16):
            with self.subTest(level=number):
                name = f"C01_L{number:03d}.json"
                self.assertEqual((active / name).read_bytes(), (OUTPUT / name).read_bytes())
                self.assertEqual(
                    (legacy / name).read_bytes(), (SOURCE / name).read_bytes(),
                    "The saved-attempt version must remain byte-for-byte available",
                )

    def test_native_solver_wins_with_early_move_margin(self) -> None:
        report = json.loads((OUTPUT.parent / "SolverFinal/CampaignSolver117.json").read_text())
        balance = json.loads((OUTPUT.parent / "BalanceSamplingFinal/CampaignSolver117.json").read_text())
        self.assertEqual(len(report["levels"]), 15)
        for number, row in enumerate(report["levels"], 1):
            with self.subTest(level=number):
                if number <= 10:
                    row = balance["levels"][number - 1]
                payload = (OUTPUT / f"C01_L{number:03d}.json").read_bytes()
                self.assertEqual(row["levelSHA256"], hashlib.sha256(payload).hexdigest())
                self.assertEqual(row["status"], "WIN_REPLAY_VERIFIED")
                winning = [trial["actions"] for trial in row["trials"] if trial["status"] == "Won"]
                self.assertTrue(winning)
                self.assertGreaterEqual(MOVES[number - 1] - min(winning), 10)

    def test_recorded_campaign_replays_fit_current_board_versions(self) -> None:
        resource = ROOT / "Unity/Assets/HeartOfTheRain/M48/Resources/HOTR_Playtests/Campaign_Replays.json"
        report = json.loads((ROOT / "Verification/Evidence/Review228/NineColumnsSolver/CampaignSolver117.json").read_text())
        rows = {item["level"]: item for item in report["levels"]}
        runs = json.loads(resource.read_text())["runs"]
        self.assertEqual([r["level"] for r in runs], [21, 28, 36, 49, 50])
        for replay in runs:
            number = replay["level"]
            with self.subTest(level=number):
                source = rows[number]
                current = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{number:03d}.json"
                self.assertEqual(hashlib.sha256(current.read_bytes()).hexdigest(), source["levelSHA256"])
                self.assertEqual(replay, source["replay"])


if __name__ == "__main__":
    unittest.main()
