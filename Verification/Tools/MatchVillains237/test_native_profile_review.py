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

    def configure_progression_completion(self):
        refs = {}
        for key in ("win_frame_evidence", "moves_remaining_evidence", "counter_extraction_evidence"):
            name = key + ".fixture"
            (self.base / name).write_bytes(key.encode())
            refs[key] = {"file": name, "sha256": self.digest(name)}
        self.value["outcome"].update({"all_goals_checked": False, "all_goals_completed": True,
            "completion_basis": "reviewed_win_and_next_home_progression", "home_level": 2,
            "goal_check_visibility_qualification": "Final Ghost check was hidden by the win transition.", **refs})

    def test_qualified_progression_completion_counts_and_displays_visibility_limit(self):
        self.configure_progression_completion()
        self.put()
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("final HUD check not separately visible", page)
        self.assertIn("Final Ghost check was hidden", page)

    def test_incomplete_progression_proofs_do_not_count(self):
        self.configure_progression_completion()
        original = copy.deepcopy(self.value["outcome"])
        for key in ("win_frame_evidence", "moves_remaining_evidence", "counter_extraction_evidence",
                    "goal_check_visibility_qualification", "completion_basis"):
            self.value["outcome"] = copy.deepcopy(original)
            self.value["outcome"].pop(key)
            self.put()
            _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
            self.assertEqual(summary["completed_profile_rows"], 0, key)
        for mutation in ({"home_level": 3}, {"completion_basis": "transport_success"}):
            self.value["outcome"] = {**original, **mutation}
            self.put()
            _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
            self.assertEqual(summary["completed_profile_rows"], 0, mutation)

    def test_progression_completion_keeps_hash_and_final_source_gates(self):
        self.configure_progression_completion()
        self.value["outcome"]["win_frame_evidence"]["sha256"] = "0" * 64
        self.put()
        _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)
        self.configure_progression_completion()
        self.value["video_sessions"][0].update(status="recording", provisional=True)
        self.put()
        _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)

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

    def test_nested_grid_attempt_and_epoch_are_explicit_without_regeneration(self):
        self.value["opening"]["grid"] = {"cols": 9, "rows": 10, "active_cells": 90}
        self.value.update(attempt_number=2, target={"version_code": 7315, "boot_id": "second_boot", "host_pid": 456})
        self.value["video_sessions"][0]["target_epoch"] = "second_boot"
        self.put()
        output = self.base / "Comparison.html"
        page, summary = Review(self.base, output).native_campaign()
        self.assertIn("9×10", page)
        self.assertIn("90 active", page)
        self.assertIn("attempt 2", page)
        self.assertIn("Boot second_boot", page)
        self.assertIn("epoch second_boot", page)
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertFalse(output.exists())

    def test_interrupted_prior_attempt_sources_link_without_counting_as_clear(self):
        prior = self.base / "PriorInterrupted.json"
        prior.write_text(json.dumps({"attempt_number": 1, "status": "interrupted", "target": {"boot_id": "old_boot"},
                         "accepted_actions": [{"action_id": "past"}],
                         "video_sessions": [{**self.value["video_sessions"][0], "status": "error", "provisional": True}]}),
                         encoding="utf-8")
        self.value.update(attempt_number=2, prior_attempts=[{"file": prior.name, "sha256": self.digest(prior.name)}])
        self.put()
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("Prior attempt 1", page)
        self.assertIn("contributes no completion", page)
        self.assertIn("unresolved/provisional recovery", page)
        self.assertIn("MP4 chunk 1", page)
        self.assertIn("PriorInterrupted.json", page)
        prior.write_bytes(prior.read_bytes() + b"changed")
        self.put()
        _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)

    def test_zero_input_pending_history_stays_visible_and_separate_from_final_sources(self):
        snapshot = self.base / "IdleError.json"
        snapshot.write_text(json.dumps({"status": "error", "pending": {"file": "unretrieved"}}), encoding="utf-8")
        self.value["zero_input_source_history"] = [{"session": "idle", "status": "error", "reviewed_input_dispatches": 0,
                    "receipt_snapshot": snapshot.name, "receipt_sha256": self.digest(snapshot.name),
                    "pending": {"file": "unretrieved"}, "provisional": True, "segments": []}]
        self.put()
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("Zero-input source history", page)
        self.assertIn("Pending clip remains unrecovered", page)
        self.assertIn("excluded from accepted-action source coverage", page)
        snapshot.write_bytes(snapshot.read_bytes() + b"changed")
        self.put()
        _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)

    def test_free_starting_aids_stay_explicit_without_inventing_inventory_debit(self):
        self.value["aids"] = {"starting_boosters_selected": 3, "in_level_tools_used": 0, "continues": 0}
        self.value["starting_aids"] = {"used": True, "offer_label": "Free",
                                       "numeric_stock_observed": False, "numeric_debit_observed": False}
        self.put()
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("Selected starters 3", page)
        self.assertIn("Starting-aid offer: Free", page)
        self.assertIn("Numeric stock/debit unobserved", page)

    def test_known_stock_and_unknown_debit_are_distinguished(self):
        self.value["starting_aids"] = {"used": True, "offer_label": "Stock3each",
                                       "numeric_stock_observed": True, "numeric_debit_observed": False}
        self.put()
        page, _ = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertIn("Numeric debit unobserved", page)
        self.assertNotIn("Numeric stock/debit unobserved", page)

    def test_decoded_counter_proof_is_clickable_and_hash_bound(self):
        frame = self.base / "decoded_counter.png"
        frame.write_bytes(b"fixture not pixels")
        self.value["outcome"]["moves_remaining_evidence"] = {"file": frame.name, "sha256": self.digest(frame.name)}
        self.put()
        page, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 1)
        self.assertIn("Decoded counter/goal frame", page)
        self.assertIn("decoded_counter.png", page)
        frame.write_bytes(b"changed")
        self.put()
        _, summary = Review(self.base, self.base / "Comparison.html").native_campaign()
        self.assertEqual(summary["completed_profile_rows"], 0)


if __name__ == "__main__":
    unittest.main()
