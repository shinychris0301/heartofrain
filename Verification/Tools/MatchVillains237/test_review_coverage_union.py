"""Offline index-authority fixtures; no gameplay, image or device assertions."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from audit_campaign_union import CoverageUnion
from build_review import Review


class ReviewCoverageUnionTests(unittest.TestCase):
    def setUp(self):
        cache = Path(__file__).resolve().parents[3] / ".verification-cache/MatchVillains237/OfflineTestTemp"
        cache.mkdir(parents=True, exist_ok=True)
        self.tmp = tempfile.TemporaryDirectory(dir=cache)
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        (self.base / "terminal.png").write_bytes(b"offline fixture, not a win image")
        registry = ("level,status,completion_evidence\n" + "".join(
            f"{number},completed,terminal.png\n" for number in range(1, 26))).encode()
        (self.base / "Levels.csv").write_bytes(registry)
        (self.base / "ObservedLevels.json").write_text('{"pending":26}', encoding="utf-8")
        self.old = {"passed": True, "requested_levels": 100, "registry_errors": [],
                    "prior_attempt_errors": [], "journal_snapshot_issues": [],
                    "registry_sha256": self.sha(registry), "sidecar_sha256": "a" * 64,
                    "registry_completed_count": 25, "completed_with_passing_artifact_checks": 25,
                    "levels": [{"level": number, "registry_status": "completed",
                                "artifact_checks_pass": True, "errors": [], "uncertainties": []}
                               for number in range(1, 26)]}
        self.native = {"schema_version": 1, "audit_kind": "offline_native_campaign_bindings",
                       "completed_levels": [], "completed_level_count": 0, "level_rows": []}
        self.add_native(1)

    @staticmethod
    def sha(raw):
        return hashlib.sha256(raw).hexdigest()

    def write(self, name, value):
        raw = json.dumps(value).encode()
        (self.base / name).write_bytes(raw)
        return self.sha(raw)

    def add_native(self, number, eligible=True):
        name = f"native_{number}.json"
        digest = self.write(name, {"level": number, "study_id": "native_study", "status": "completed"})
        self.native["level_rows"].append({"level": number, "study_id": "native_study",
            "asserted_status": "completed", "eligible_completed": eligible, "errors": [],
            "ledger": name, "ledger_sha256": digest, "accounting_status": "qualified_fixture"})
        self.native["completed_levels"] = sorted(row["level"] for row in self.native["level_rows"]
                                                 if row["eligible_completed"])
        self.native["completed_level_count"] = len(self.native["completed_levels"])

    def select(self):
        old_sha = self.write("original.json", self.old)
        native_sha = self.write("native.json", self.native)
        report = CoverageUnion(self.base).combine("original.json", old_sha, "native.json", native_sha)
        self.select_report(report)
        return report

    def select_report(self, report):
        digest = self.write("union.json", report)
        self.write("CoverageUnionSelection.json", {"schema_version": 1,
                   "union_report": {"file": "union.json", "sha256": digest}})

    def build(self):
        review = Review(self.base, self.base / "Comparison.html")
        result = review.build()
        return result, (self.base / "Comparison.html").read_text(encoding="utf-8")

    def assert_rejected(self, result, page):
        self.assertEqual(result["completed_levels"], 25)
        self.assertEqual(result["original_registry_completed_levels"], 25)
        self.assertEqual(result["unique_coverage"]["authority"], "manual_registry")
        self.assertEqual(result["unique_coverage"]["selection_status"], "rejected")
        self.assertIn("Selected cross-profile coverage rejected", page)
        self.assertIn("<strong>25 / 100</strong>", page)

    def test_absent_selection_preserves_original_metric_and_inputs(self):
        before = {path.name: path.read_bytes() for path in self.base.iterdir()}
        result, page = self.build()
        self.assertEqual(result["completed_levels"], 25)
        self.assertEqual(result["unique_coverage"]["selection_status"], "absent")
        self.assertIn("Count comes exclusively from unique manual", page)
        self.assertNotIn("Selected coverage union", page)
        for name, raw in before.items():
            self.assertEqual((self.base / name).read_bytes(), raw)
        self.assertFalse((self.base / "CoverageUnionSelection.json").exists())

    def test_replayed_level_counts_once_and_does_not_rewrite_original_registry(self):
        self.select()
        before = (self.base / "Levels.csv").read_bytes()
        result, page = self.build()
        self.assertEqual(result["completed_levels"], 25)
        self.assertEqual(result["unique_coverage"]["replayed_levels_counted_once"], [1])
        self.assertEqual(result["unique_coverage"]["authority"], "audited_cross_profile_union")
        self.assertIn("Repeated level clears count once", page)
        self.assertEqual((self.base / "Levels.csv").read_bytes(), before)

    def test_new_native26_updates_unique_header_and_gap_but_not_original_table(self):
        self.add_native(26)
        self.select()
        result, page = self.build()
        self.assertEqual(result["completed_levels"], 26)
        self.assertEqual(result["original_registry_completed_levels"], 25)
        self.assertEqual(result["unique_coverage"]["new_native_levels"], [26])
        self.assertIn("<strong>26 / 100</strong>", page)
        self.assertIn("74 of 100 levels lack an audited completion", page)
        self.assertIn("Original profile registry · Levels 1–100", page)
        self.assertIn("opening-budget chart and original level table use only the original", page)
        self.assertIn("union.json", page)
        self.assertIn("CoverageUnionSelection.json", page)

    def test_pending_native26_supplies_no_completion(self):
        self.add_native(26, eligible=False)
        self.select()
        result, _ = self.build()
        self.assertEqual(result["completed_levels"], 25)
        self.assertNotIn(26, result["unique_coverage"]["completed_levels"])

    def test_forged_union_count_rejected_even_with_new_selection_hash(self):
        report = self.select()
        report["completed_level_count"] = 100
        self.select_report(report)
        self.assert_rejected(*self.build())

    def test_forged_profile_record_rejected_even_with_new_selection_hash(self):
        report = self.select()
        report["profile_completion_records"][0]["profile"] = "unreviewed_profile"
        self.select_report(report)
        self.assert_rejected(*self.build())

    def test_tampered_report_ledger_or_audit_rejected(self):
        for name in ("union.json", "native_1.json", "native.json", "original.json"):
            with self.subTest(name=name):
                self.select()
                path = self.base / name
                raw = path.read_bytes()
                path.write_bytes(raw + b" ")
                self.assert_rejected(*self.build())
                path.write_bytes(raw)

    def test_missing_report_ledger_or_audit_rejected(self):
        for name in ("union.json", "native_1.json", "native.json", "original.json"):
            with self.subTest(name=name):
                self.select()
                path = self.base / name
                raw = path.read_bytes()
                path.unlink()
                self.assert_rejected(*self.build())
                path.write_bytes(raw)

    def test_registry_bytes_must_still_match_the_frozen_audit(self):
        self.select()
        registry = self.base / "Levels.csv"
        registry.write_bytes(registry.read_bytes() + b"\n")
        self.assert_rejected(*self.build())

    def test_source_audit_path_escape_rejected_even_with_rebound_report(self):
        report = self.select()
        report["sources"]["native_audit"]["file"] = "../native.json"
        self.select_report(report)
        self.assert_rejected(*self.build())

    def test_report_path_outside_evidence_or_remote_rejected(self):
        self.select()
        for name in ("../union.json", "https://example.test/union.json"):
            with self.subTest(name=name):
                self.write("CoverageUnionSelection.json", {"schema_version": 1,
                    "union_report": {"file": name, "sha256": "a" * 64}})
                self.assert_rejected(*self.build())

    def test_malformed_selection_and_schema_rejected(self):
        for value in ({"schema_version": True}, {"schema_version": 2},
                      {"schema_version": 1, "union_report": []}, ["union.json"]):
            with self.subTest(value=value):
                self.write("CoverageUnionSelection.json", value)
                self.assert_rejected(*self.build())
        (self.base / "CoverageUnionSelection.json").write_text("{", encoding="utf-8")
        self.assert_rejected(*self.build())

    def test_later_sidecar_metadata_can_change_without_supplying_completions(self):
        self.select()
        (self.base / "ObservedLevels.json").write_text('{"completed":[1,2,26,100]}', encoding="utf-8")
        result, _ = self.build()
        self.assertEqual(result["unique_coverage"]["authority"], "audited_cross_profile_union")
        self.assertEqual(result["completed_levels"], 25)
        self.assertFalse(result["unique_coverage"]["current_sidecar_matches_selected_snapshot"])

    def test_malformed_nested_report_or_source_audit_falls_back_visibly(self):
        report = self.select()
        report["sources"]["original_sidecar_binding"] = "invalid nested object"
        self.select_report(report)
        self.assert_rejected(*self.build())

        report = self.select()
        self.native["level_rows"] = [None]
        report["sources"]["native_audit"]["sha256"] = self.write("native.json", self.native)
        self.select_report(report)
        self.assert_rejected(*self.build())

    def test_recomputed_registry_must_match_eligible_original_rows(self):
        self.select()
        (self.base / "terminal.png").unlink()
        result, page = self.build()
        self.assertEqual(result["completed_levels"], 0)
        self.assertEqual(result["unique_coverage"]["selection_status"], "rejected")
        self.assertIn("eligible registry rows", page)

    def test_no_automatic_latest_report_selection(self):
        self.add_native(26)
        report = self.select()
        (self.base / "CoverageUnionSelection.json").unlink()
        self.write("UnionCoverage_Latest_100.json", {**report, "completed_level_count": 100})
        result, _ = self.build()
        self.assertEqual(result["completed_levels"], 25)
        self.assertEqual(result["unique_coverage"]["selection_status"], "absent")


if __name__ == "__main__":
    unittest.main()
