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

    def continue_review(self):
        offer = self.boot / "Screens/offer.png"
        offer.write_bytes(b"reviewed virtual coin continue offer fixture")
        ref = self.journal.reference(offer)
        self.journal.rows.append({"phase": "capture", "utc": "01.5", "file": "Screens/offer.png",
                                  "sha256": ref["sha256"]})
        self.ledger["opening"]["moves"] = 0
        review = {**self.review, "before": {"moves": 0}, "after": {"moves": 5}, "move_debit": 0,
                  "move_credit": 5, "credit_kind": "coin_continue", "cost_coins": 900,
                  "move_credit_reason": "Reviewed +5 offer and actual counter credit.",
                  "zero_move_reason": "Continue does not consume a board move.", "offer_evidence": ref}
        return review

    def test_reviewed_coin_continue_credits_moves_once(self):
        review = self.continue_review()
        item = self.journal.append_review(self.ledger, review)
        self.assertEqual(item["move_credit"], 5)
        self.assertEqual(item["after"]["moves"], 5)
        with self.assertRaisesRegex(ValueError, "already exists"):
            self.journal.append_review(self.ledger, review)

    def test_invalid_continue_fields_do_not_mutate_ledger(self):
        review = self.continue_review()
        for changes in ({"credit_kind": "reward"}, {"cost_coins": True}, {"cost_coins": 0},
                        {"move_credit_reason": " "}, {"move_credit": True}, {"move_credit": -5},
                        {"move_debit": 1}, {"after": {"moves": 6}}, {"move_credit": 0}):
            before = copy.deepcopy(self.ledger)
            with self.subTest(changes=changes), self.assertRaises(ValueError):
                self.journal.append_review(self.ledger, {**review, **changes})
            self.assertEqual(before, self.ledger)

    def test_continue_requires_offer_bound_to_earlier_capture(self):
        review = self.continue_review()
        for changes in ({"offer_evidence": None}, {"offer_evidence": {"file": "missing.png", "sha256": "0" * 64}},
                        {"offer_evidence": {**review["offer_evidence"], "sha256": "0" * 64}}):
            with self.subTest(changes=changes), self.assertRaises((ValueError, OSError)):
                self.journal.append_review(self.ledger, {**review, **changes})
        self.journal.rows[-1]["utc"] = "03"
        with self.assertRaisesRegex(ValueError, "before its input"):
            self.journal.append_review(self.ledger, review)

    def test_continue_cannot_credit_a_nonzero_board_or_reuse_old_offer(self):
        review = self.continue_review()
        self.ledger["opening"]["moves"] = 1
        with self.assertRaisesRegex(ValueError, "coin continue"):
            self.journal.append_review(self.ledger, {**review, "before": {"moves": 1}, "after": {"moves": 6}})
        self.ledger["accepted_actions"] = [{"action_id": "previous", "after": {"moves": 0},
                                            "after_receipt_utc": "01.8"}]
        with self.assertRaisesRegex(ValueError, "predates"):
            self.journal.append_review(self.ledger, review)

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

    def test_explicit_epoch_tags_bind_review_and_video_without_rewriting_source(self):
        self.review["target_epoch"] = "original_boot"
        self.assertEqual(self.journal.append_review(self.ledger, self.review)["target_epoch"], "original_boot")
        canonical = self.boot / "VideoSessions/session1.json"
        atomic_json(canonical, {"session": "session1", "status": "recording",
                    "pending": {"file": "live.mp4"}, "native_ready": True, "segments": []})
        raw = canonical.read_bytes()
        item = self.journal.recordings(["session1"], target_epoch="original_boot")[0]
        self.assertEqual(item["target_epoch"], "original_boot")
        self.assertEqual(canonical.read_bytes(), raw)
        with self.assertRaisesRegex(ValueError, "target epoch"):
            self.journal.recordings(["session1"], target_epoch="")

    def test_unresolved_error_is_snapshotted_with_pending_and_stays_provisional(self):
        canonical = self.boot / "VideoSessions/session1.json"
        atomic_json(canonical, {"session": "session1", "status": "error", "error": "bound host disappeared",
                    "pending": {"file": "unrecovered.mp4"}, "native_ready": False, "ended_utc": "05", "segments": []})
        item = self.journal.recordings(["session1"])[0]
        self.assertTrue(item["provisional"])
        self.assertFalse(item["recovery_complete"])
        self.assertEqual(item["pending"]["file"], "unrecovered.mp4")
        self.assertEqual((self.base / item["receipt_snapshot"]).read_bytes(), canonical.read_bytes())

    def test_explicit_adb_route_is_carried_from_raw_action_and_source(self):
        raw = next(row for row in self.journal.rows if row.get("phase") == "before")
        raw["adb_server_port"] = 5047
        self.review["adb_server_port"] = 5041
        self.assertEqual(self.journal.append_review(self.ledger, self.review)["adb_server_port"], 5047)
        canonical = self.boot / "VideoSessions/session1.json"
        atomic_json(canonical, {"session": "session1", "status": "recording", "adb_server_port": 5047,
                    "pending": {"file": "live.mp4"}, "native_ready": True, "segments": []})
        self.assertEqual(self.journal.recordings(["session1"])[0]["adb_server_port"], 5047)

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
