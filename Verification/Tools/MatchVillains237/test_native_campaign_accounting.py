"""Offline accounting regressions; no emulator, Unity, network or live API calls."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from native_campaign_accounting import NativeJournal, atomic_json


class NativeAccountingTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        self.boot = self.base / "Boot_test"
        (self.boot / "Screens").mkdir(parents=True)
        (self.boot / "VideoSessions").mkdir()
        self.rows = [{"phase": "video_start", "session": "session1", "utc": "01"}]
        for suffix in ("before", "after"):
            raw = suffix.encode()
            path = self.boot / "Screens" / (suffix + ".png")
            path.write_bytes(raw)
            self.rows.append({"phase": "capture", "action_id": "a1", "label": "raw_" + suffix,
                              "file": "Screens/" + path.name, "sha256": hashlib.sha256(raw).hexdigest()})
        self.rows += [{"phase": "before", "action_id": "a1", "utc": "02", "label": "raw_label",
                       "action": "swipe", "values": [1, 2, 3, 4, 350]},
                      {"phase": "dispatch_result", "action_id": "a1", "utc": "03", "dispatch_status": "adb_completed"},
                      {"phase": "after", "action_id": "a1", "utc": "04"}]
        (self.boot / "Actions.jsonl").write_text("\n".join(json.dumps(r) for r in self.rows), encoding="utf-8")
        self.journal = NativeJournal(self.base, "Boot_test")
        self.ledger = {"opening": {"moves": 30, "goals": {"crates": 45}}, "accepted_actions": [], "blocked_requests": []}
        self.review = {"action_id": "a1", "before": {"moves": 30, "crates": 45},
                       "after": {"moves": 29, "crates": 42}, "reviewer": "pilot",
                       "acceptance_basis": "Explicit manually reviewed result."}

    def test_review_is_required_and_raw_label_cannot_be_overridden(self):
        self.review["label"] = "misleading_override"
        item = self.journal.append_review(self.ledger, self.review)
        self.assertEqual(item["label"], "raw_label")
        self.assertEqual(self.ledger["last_explicitly_reviewed_checkpoint"]["moves"], 29)

    def test_duplicate_review_is_rejected_without_double_debit(self):
        self.journal.append_review(self.ledger, self.review)
        unchanged = copy.deepcopy(self.ledger)
        with self.assertRaisesRegex(ValueError, "already exists"):
            self.journal.append_review(self.ledger, self.review)
        self.assertEqual(self.ledger, unchanged)

    def test_broken_chain_does_not_mutate_ledger(self):
        before = copy.deepcopy(self.ledger)
        self.review["before"]["moves"] = 29
        with self.assertRaisesRegex(ValueError, "breaks"):
            self.journal.append_review(self.ledger, self.review)
        self.assertEqual(self.ledger, before)

    def test_zero_move_tool_requires_explicit_reason(self):
        self.review["after"]["moves"] = 30
        self.review["move_debit"] = 0
        with self.assertRaisesRegex(ValueError, "explicit reason"):
            self.journal.append_review(self.ledger, self.review)
        self.review["zero_move_reason"] = "Mandatory free tool tutorial."
        self.journal.append_review(self.ledger, self.review)
        self.assertEqual(self.ledger["accepted_actions"][0]["after"]["moves"], 30)

    def test_batch_review_can_omit_unknown_intermediate_goals_without_inventing_them(self):
        self.review["before"] = {"moves": 30}
        self.review["after"] = {"moves": 29}
        self.journal.append_review(self.ledger, self.review)
        self.assertNotIn("crates", self.ledger["accepted_actions"][0]["after"])
        self.assertEqual(self.ledger["opening"]["goals"]["crates"], 45)

    def test_blocked_request_cannot_be_counted_as_accepted(self):
        self.ledger["blocked_requests"] = [{"action_id": "a1"}]
        with self.assertRaisesRegex(ValueError, "Blocked"):
            self.journal.append_review(self.ledger, self.review)

    def test_error_recovery_preserves_error_and_immutable_receipt(self):
        (self.boot / "Video").mkdir()
        movie = self.boot / "Video/clip.mp4"
        movie.write_bytes(b"retained movie fixture")
        segment = {"file": "Video/clip.mp4", "bytes": movie.stat().st_size,
                   "sha256": hashlib.sha256(movie.read_bytes()).hexdigest(),
                   "ended_utc": "04", "recovered_after_error": True}
        state = {"session": "session1", "status": "error", "error": "cap race", "ended_utc": "05",
                 "pending": None, "native_ready": False, "segments": [segment]}
        canonical = self.boot / "VideoSessions/session1.json"
        atomic_json(canonical, state)
        item = self.journal.recordings(["session1"])[0]
        self.assertEqual(item["status"], "error")
        self.assertTrue(item["recovery_complete"])
        self.assertTrue(item["segments"][0]["recovered_after_error"])
        self.assertEqual((self.base / item["receipt_snapshot"]).read_bytes(), canonical.read_bytes())

    def test_active_receipt_is_not_hash_bound_or_relabelled_stopped(self):
        atomic_json(self.boot / "VideoSessions/session1.json", {"session": "session1", "status": "recording",
                    "pending": {"file": "live.mp4"}, "native_ready": True, "segments": []})
        item = self.journal.recordings(["session1"])[0]
        self.assertEqual(item["status"], "recording")
        self.assertTrue(item["provisional"])
        self.assertNotIn("receipt_sha256", item)

    def test_evidence_escape_and_hash_mismatch_are_rejected(self):
        with self.assertRaises(ValueError):
            self.journal.local("../outside.json")
        with self.assertRaisesRegex(ValueError, "hash differs"):
            self.journal.reference("Screens/before.png", "0" * 64, boot_relative=True)

    def test_observed_counter_transition_does_not_invent_an_accepted_action(self):
        self.journal.append_review(self.ledger, self.review)
        later = self.boot / "Screens/observed28.png"
        later.write_bytes(b"separate observed28 fixture")
        transition = {"transition_id": "d1", "kind": "unattributed_observed_counter_state_transition",
                      "accepted_action": False, "cause": "unknown", "reviewer": "Root_fixture",
                      "review_basis": "Two explicitly reviewed counter observations.",
                      "no_new_issued_observer_input_request_between": True,
                      "before": {"moves": 29}, "after": {"moves": 28},
                      "before_evidence": self.journal.reference("Screens/after.png", boot_relative=True),
                      "after_evidence": self.journal.reference(later)}
        self.journal.apply_observed_transition(self.ledger, transition)
        self.assertEqual(len(self.ledger["accepted_actions"]), 1)
        self.assertEqual(self.ledger["last_explicitly_reviewed_checkpoint"]["moves"], 28)
        self.assertEqual(self.ledger["observed_discontinuities"][0]["after_accepted_action_count"], 1)
        unchanged = copy.deepcopy(self.ledger)
        with self.assertRaisesRegex(ValueError, "already exists"):
            self.journal.apply_observed_transition(self.ledger, transition)
        self.assertEqual(self.ledger, unchanged)


if __name__ == "__main__":
    unittest.main()
