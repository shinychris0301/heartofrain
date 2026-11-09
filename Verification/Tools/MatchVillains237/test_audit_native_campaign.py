"""Offline source-contract fixtures; no device, codec or image-content tests."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from audit_native_campaign import NativeCampaignAudit, union_level_sets


class NativeSourceAuditTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        self.boot = self.base / "ADBBlueStacks/Boot_fixture"
        self.target = {"serial": "127.0.0.1:6610", "boot_id": "fixture", "host_pid": 987,
                       "package": "com.goodjobgames.matchvillains", "version_code": 7315}
        self.identity = {key: self.target[key] for key in ("serial", "boot_id", "host_pid")}
        self.t = lambda second: f"2026-11-09T00:00:{second:02d}+00:00"
        self.before = self.blob("Screens/before.png", b"before fixture")
        self.after = self.blob("Screens/after.png", b"after fixture")
        self.home = self.blob("Screens/home.png", b"home fixture")
        self.movie = self.blob("Video/fixture_s1_0001.mp4", b"not a codec test")
        self.segment = {"file": "Video/fixture_s1_0001.mp4", "sha256": self.movie["sha256"],
                        "bytes": len(b"not a codec test"), "ended_utc": self.t(8), "recovered_after_error": False}
        self.state = {"session": "fixture_s1", "status": "stopped", "serial": self.target["serial"],
                      "host_pid": 123, "bluestacks_target": self.identity, "started_utc": self.t(0),
                      "ended_utc": self.t(10), "native_ready": False, "pending": None, "segments": [self.segment]}
        self.canonical = self.boot / "VideoSessions/fixture_s1.json"
        self.write_json(self.canonical, self.state)
        self.rows = [self.row(phase="video_start", session="fixture_s1", utc=self.t(0)),
                     self.row(phase="video_segment_begin", session="fixture_s1", utc=self.t(1), file=self.segment["file"]),
                     self.row(phase="capture", action_id="a1", label="raw_before", utc=self.t(2),
                              file="Screens/before.png", sha256=self.before["sha256"]),
                     self.row(phase="before", action_id="a1", label="raw", action="swipe", values=[1, 2, 3, 4, 350],
                              utc=self.t(3), before="Screens/before.png"),
                     self.row(phase="dispatch_result", action_id="a1", utc=self.t(4), dispatch_status="adb_completed", adb_exit_code=0),
                     self.row(phase="capture", action_id="a1", label="raw_after", utc=self.t(5),
                              file="Screens/after.png", sha256=self.after["sha256"]),
                     self.row(phase="after", action_id="a1", utc=self.t(6), dispatch_status="adb_completed", after="Screens/after.png"),
                     self.row(phase="capture", action_id="home_capture", label="home", utc=self.t(7),
                              file="Screens/home.png", sha256=self.home["sha256"])]
        self.write_journal()
        package = self.base / "Package.json"
        self.write_json(package, {"target": self.identity, "package": self.target["package"],
                                  "versionCode": "7315 minSdk=29 targetSdk=36"})
        action = {"action_id": "a1", "label": "raw", "action": "swipe", "values": [1, 2, 3, 4, 350],
                  "request_utc": self.t(3), "dispatch_receipt_utc": self.t(4), "after_receipt_utc": self.t(6),
                  "before": {"moves": 30, "crates": 3}, "after": {"moves": 29, "crates": 0},
                  "reviewer": "offline_fixture_pilot", "acceptance_basis": "Explicit fixture assertion, not pixels.",
                  "before_evidence": self.before, "after_evidence": self.after,
                  "video_session": "fixture_s1", "source_segment_at_request": self.movie["file"]}
        self.value = {"schema_version": 1, "study_id": "offline_fixture", "level": 1, "status": "completed",
                      "target": self.target, "installed_package_evidence": self.ref(package),
                      "opening": {"moves": 30, "goals": {"crates": 3}, "evidence": self.before},
                      "accepted_actions": [action], "blocked_requests": [], "non_debit_requests": [],
                      "video_sessions": [{"session": "fixture_s1", "status": "stopped", "receipt": self.relative(self.canonical),
                                          "receipt_sha256": self.ref(self.canonical)["sha256"],
                                          "segments": [{**self.segment, "file": self.movie["file"]}]}],
                      "outcome": {"result": "win", "all_goals_checked": True, "moves_remaining": 29,
                                  "terminal_evidence": self.after, "home_evidence": self.home, "reviewer": "offline_fixture_pilot"}}
        self.ledger = self.base / "ADBBlueStacks/NativeCampaign/Levels/L001.json"
        self.save()

    def relative(self, path):
        return path.relative_to(self.base).as_posix()

    def ref(self, path):
        return {"file": self.relative(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}

    def blob(self, relative, data):
        path = self.boot / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
        return self.ref(path)

    @staticmethod
    def write_json(path, value):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(value), encoding="utf-8")

    def row(self, **fields):
        return {"serial": self.target["serial"], "bluestacks_target": self.identity, **fields}

    def write_journal(self, tail=""):
        (self.boot / "Actions.jsonl").write_text("\n".join(json.dumps(row) for row in self.rows) + "\n" + tail, encoding="utf-8")

    def save(self):
        self.write_json(self.ledger, self.value)

    def result(self):
        self.save()
        return NativeCampaignAudit(self.base).audit()

    def test_valid_bindings_and_union_count_overlap_once(self):
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        self.assertEqual(result["level_rows"][0]["ledger_sha256"], self.ref(self.ledger)["sha256"])
        self.assertEqual(len(result["contract_source_sha256"]), 64)
        self.assertEqual(len(union_level_sets(range(1, 26), range(1, 26))), 25)
        self.assertEqual(len(union_level_sets(range(1, 26), range(1, 27))), 26)
        for invalid in (True, 0, 101, "26"):
            with self.assertRaises(ValueError):
                union_level_sets([invalid])

    def test_changed_movie_or_terminal_is_excluded(self):
        for ref in (self.movie, self.after):
            path = self.base / ref["file"]
            original = path.read_bytes()
            path.write_bytes(original + b"changed")
            self.assertEqual(self.result()["completed_levels"], [])
            path.write_bytes(original)

    def test_actual_active_receipt_cannot_be_relabelled_stopped(self):
        self.state.update({"status": "recording", "native_ready": True})
        self.write_json(self.canonical, self.state)
        self.value["video_sessions"][0]["receipt_sha256"] = self.ref(self.canonical)["sha256"]
        self.assertEqual(self.result()["completed_levels"], [])

    def test_error_recovered_after_worker_end_keeps_error_and_is_eligible(self):
        self.state.update({"status": "error", "error": "cap race"})
        self.segment.update({"recovered_after_error": True, "ended_utc": self.t(20)})
        self.write_json(self.canonical, self.state)
        snapshot = self.base / "ErrorSnapshot.json"
        snapshot.write_bytes(self.canonical.read_bytes())
        item = self.value["video_sessions"][0]
        item.update({"status": "error", "error": "cap race", "recovery_complete": True,
                     "receipt_snapshot": self.relative(snapshot), "receipt_sha256": self.ref(snapshot)["sha256"],
                     "segments": [{**self.segment, "file": self.movie["file"]}]})
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        self.assertEqual(result["level_rows"][0]["sources"][0]["status"], "error")
        self.assertEqual(result["level_rows"][0]["sources"][0]["recovered_segments"], 1)

    def test_known_no_debit_request_cannot_also_be_an_accepted_action(self):
        self.value["non_debit_requests"] = [{"action_id": "a1"}]
        self.assertEqual(self.result()["completed_levels"], [])

    def test_zero_move_requires_reason_and_unknown_goal_counts_may_be_omitted(self):
        action = self.value["accepted_actions"][0]
        action["before"] = {"moves": 30}
        action["after"] = {"moves": 30}
        action["move_debit"] = 0
        self.value["outcome"]["moves_remaining"] = 30
        self.assertEqual(self.result()["completed_levels"], [])
        action["zero_move_reason"] = "Explicit free tool tutorial fixture."
        self.assertEqual(self.result()["completed_levels"], [1])

    def test_target_or_package_version_mismatch_is_excluded(self):
        self.value["target"] = {**self.target, "version_code": 9999}
        self.assertEqual(self.result()["completed_levels"], [])
        self.value["target"] = copy.deepcopy(self.target)
        self.rows[4]["bluestacks_target"] = {**self.identity, "host_pid": 988}
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])

    def test_duplicate_ledger_or_action_does_not_supply_extra_coverage(self):
        self.write_json(self.ledger.with_name("L002.json"), self.value)
        self.assertEqual(self.result()["completed_levels"], [])

    def test_later_partial_append_is_qualified_without_hiding_required_records(self):
        self.write_journal('{"phase":')
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        self.assertTrue(result["journal_qualifications"])
        self.rows = self.rows[:4]
        self.write_journal('{"phase":')
        self.assertEqual(self.result()["completed_levels"], [])

    def test_pending_ledger_is_excluded_without_being_a_completed_assertion_failure(self):
        self.value["status"] = "ongoing"
        result = self.result()
        self.assertEqual(result["completed_levels"], [])
        self.assertFalse(result["level_rows"][0]["errors"])

    def add_observed_transition_fixture(self):
        before = self.blob("Screens/observed29.png", b"counter29 fixture")
        after = self.blob("Screens/observed28.png", b"counter28 fixture")
        self.rows[-1]["utc"] = self.t(11)
        self.rows += [self.row(phase="capture", action_id="obs1", label="observed29", utc=self.t(7),
                               file="Screens/observed29.png", sha256=before["sha256"]),
                      self.row(phase="capture", action_id="obs2", label="observed28", utc=self.t(8),
                               file="Screens/observed28.png", sha256=after["sha256"])]
        self.write_journal()
        self.state["ended_utc"] = self.t(12)
        self.write_json(self.canonical, self.state)
        self.value["video_sessions"][0]["receipt_sha256"] = self.ref(self.canonical)["sha256"]
        self.value["observed_discontinuities"] = [{
            "transition_id": "d1", "kind": "unattributed_observed_counter_state_transition",
            "accepted_action": False, "cause": "unknown", "reviewer": "Root_fixture",
            "review_basis": "Explicit two-frame counter observation, no cause inferred.",
            "no_new_issued_observer_input_request_between": True,
            "before": {"moves": 29}, "after": {"moves": 28},
            "before_evidence": before, "after_evidence": after,
            "after_accepted_action_count": 1}]
        self.value["outcome"].update({"moves_remaining": 28, "terminal_evidence": after})

    def test_qualified_observed_transition_preserves_completion_without_inventing_action(self):
        self.add_observed_transition_fixture()
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        row = result["level_rows"][0]
        self.assertEqual(row["accepted_action_count"], 1)
        self.assertEqual(row["accounting_status"], "qualified_unattributed_observed_counter_transition")
        self.assertFalse(row["accounting_qualifications"][0]["accepted_action"])
        self.value.pop("observed_discontinuities")
        self.assertEqual(self.result()["completed_levels"], [])

    def test_unreviewed_or_contradicted_no_input_transition_is_rejected(self):
        self.add_observed_transition_fixture()
        transition = self.value["observed_discontinuities"][0]
        transition["accepted_action"] = True
        self.assertEqual(self.result()["completed_levels"], [])
        transition["accepted_action"] = False
        self.rows.append(self.row(phase="before", action_id="unexpected", action="tap",
                                  utc="2026-11-09T00:00:07.500000+00:00"))
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])


if __name__ == "__main__":
    unittest.main()
