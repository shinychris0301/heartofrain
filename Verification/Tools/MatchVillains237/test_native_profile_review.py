"""Offline profile-count separation regressions; fixtures are not gameplay tests."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from build_review import Review


class NativeProfileReviewTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        self.levels = self.base / "ADBBlueStacks/NativeCampaign/Levels"
        self.levels.mkdir(parents=True)
        for name in ("terminal.png", "home.png"):
            (self.base / name).write_bytes(b"offline fixture")
        (self.base / "Boot/Video").mkdir(parents=True)
        (self.base / "Boot/VideoSessions").mkdir()
        (self.base / "Boot/Video/clip.mp4").write_bytes(b"offline movie fixture")
        self.state = {"session": "fixture", "status": "stopped", "native_ready": False,
                      "pending": None, "ended_utc": "04", "segments": [
                          {"file": "Video/clip.mp4", "bytes": (self.base / "Boot/Video/clip.mp4").stat().st_size,
                           "sha256": self.digest("Boot/Video/clip.mp4"), "recovered_after_error": False}]}
        self.receipt = "Boot/VideoSessions/fixture.json"
        (self.base / self.receipt).write_text(json.dumps(self.state), encoding="utf-8")
        self.value = {"schema_version": 1, "study_id": "separate_profile", "level": 1,
                      "status": "completed", "target": {"version_code": 7315},
                      "opening": {"moves": 30, "goals": {"crates": 45}},
                      "accepted_actions": [], "blocked_requests": [],
                      "outcome": {"result": "win", "all_goals_checked": True,
                                  "terminal_evidence": {"file": "terminal.png", "sha256": self.digest("terminal.png")},
                                  "home_evidence": {"file": "home.png", "sha256": self.digest("home.png")}},
                      "video_sessions": [{"session": "fixture", "status": "stopped",
                                          "receipt": self.receipt, "receipt_sha256": self.digest(self.receipt),
                                          "segments": [{"file": "Boot/Video/clip.mp4",
                                                        "sha256": self.digest("Boot/Video/clip.mp4"),
                                                        "recovered_after_error": False}]}]}

    def digest(self, name):
        return hashlib.sha256((self.base / name).read_bytes()).hexdigest()

    def put(self, name="L001.json", value=None):
        (self.levels / name).write_text(json.dumps(value or self.value), encoding="utf-8")

    def test_duplicate_native_clear_does_not_inflate_primary_or_export_counts(self):
        registry = self.base / "Levels.csv"
        registry.write_text("level,status,completion_evidence\n1,completed,terminal.png\n", encoding="utf-8")
        before = hashlib.sha256(registry.read_bytes()).hexdigest()
        self.put()
        result = Review(self.base, self.base / "Comparison.html").build()
        self.assertEqual(result["completed_levels"], 1)
        self.assertEqual(result["separate_native_profile"]["completed_profile_rows"], 1)
        self.assertEqual(result["verified_browser_review_copies"], 0)
        self.assertEqual(hashlib.sha256(registry.read_bytes()).hexdigest(), before)

    def test_internal_duplicate_identity_is_excluded_despite_different_filenames(self):
        self.put()
        self.put("L002.json")
        review = Review(self.base, self.base / "Comparison.html")
        _, summary = review.native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)
        self.assertTrue(any("duplicate ledger identity" in warning for warning in review.warnings))

    def test_active_or_missing_receipt_cannot_count_as_finalized_native_clear(self):
        for mutation in ("active", "missing"):
            value = copy.deepcopy(self.value)
            if mutation == "active":
                value["video_sessions"][0].update({"status": "recording", "provisional": True})
            else:
                value["video_sessions"][0]["receipt"] = "missing.json"
            self.put(value=value)
            _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
            self.assertEqual(summary["completed_profile_rows"], 0)

    def test_recovered_error_is_visible_and_never_relabelled_stopped(self):
        value = copy.deepcopy(self.value)
        value["video_sessions"][0].update({"status": "error", "error": "cap race", "recovery_complete": True})
        value["video_sessions"][0]["segments"][0]["recovered_after_error"] = True
        self.state.update({"status": "error", "error": "cap race"})
        self.state["segments"][0]["recovered_after_error"] = True
        (self.base / self.receipt).write_text(json.dumps(self.state), encoding="utf-8")
        value["video_sessions"][0]["receipt_sha256"] = self.digest(self.receipt)
        self.put(value=value)
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("<strong>error</strong>", page)
        self.assertIn("recovered after error", page)
        self.assertNotIn("<strong>stopped</strong>", page)

    def test_tampered_terminal_home_movie_or_receipt_excludes_profile_clear(self):
        for name in ("terminal.png", "home.png", "Boot/Video/clip.mp4", self.receipt):
            path = self.base / name
            original = path.read_bytes()
            try:
                path.write_bytes(original + b"changed")
                self.put()
                _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
                self.assertEqual(summary["completed_profile_rows"], 0, name)
            finally:
                path.write_bytes(original)

    def test_stale_stopped_ledger_cannot_override_actual_active_or_wrong_session_receipt(self):
        for mutation in ({"status": "recording", "native_ready": True}, {"session": "different"}):
            state = copy.deepcopy(self.state)
            state.update(mutation)
            (self.base / self.receipt).write_text(json.dumps(state), encoding="utf-8")
            value = copy.deepcopy(self.value)
            value["video_sessions"][0]["receipt_sha256"] = self.digest(self.receipt)
            self.put(value=value)
            _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
            self.assertEqual(summary["completed_profile_rows"], 0)


if __name__ == "__main__":
    unittest.main()
