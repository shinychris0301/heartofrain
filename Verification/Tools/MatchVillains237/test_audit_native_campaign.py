"""Offline source-contract fixtures; no device, codec or image-content tests."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from audit_native_campaign import NativeCampaignAudit, timestamp, union_level_sets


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

    def configure_progression_completion(self):
        outcome = self.value["outcome"]
        outcome.update({"all_goals_checked": False, "all_goals_completed": True,
                        "completion_basis": "reviewed_win_and_next_home_progression", "home_level": 2,
                        "goal_check_visibility_qualification": "Final collection transitions directly to the reviewed win.",
                        "win_frame_evidence": self.blob("Derived/win.png", b"reviewed win frame"),
                        "moves_remaining_evidence": self.blob("Derived/counter.png", b"reviewed counter frame"),
                        "counter_extraction_evidence": self.blob("Derived/extraction.json", b"bound extraction fixture")})

    def test_reviewed_progression_win_counts_without_claiming_unseen_goal_check(self):
        self.configure_progression_completion()
        self.assertEqual(self.result()["completed_levels"], [1])
        self.assertIs(self.value["outcome"]["all_goals_checked"], False)

    def test_progression_win_requires_win_frame(self):
        self.configure_progression_completion()
        self.value["outcome"].pop("win_frame_evidence")
        self.assertEqual(self.result()["completed_levels"], [])

    def test_progression_win_requires_literal_next_level_assertion(self):
        self.configure_progression_completion()
        for wrong in (None, 1, 3, True, "2"):
            self.value["outcome"]["home_level"] = wrong
            self.assertEqual(self.result()["completed_levels"], [])

    def test_progression_win_requires_nonempty_visibility_qualification(self):
        self.configure_progression_completion()
        for wrong in (None, "", "   ", True):
            self.value["outcome"]["goal_check_visibility_qualification"] = wrong
            self.assertEqual(self.result()["completed_levels"], [])

    def test_progression_win_rejects_misused_basis_or_truth_assertions(self):
        self.configure_progression_completion()
        original = copy.deepcopy(self.value["outcome"])
        for mutation in ({"completion_basis": "transport_success"}, {"result": "pending"},
                         {"all_goals_completed": False}, {"all_goals_completed": 1},
                         {"all_goals_checked": None}):
            self.value["outcome"] = {**original, **mutation}
            self.assertEqual(self.result()["completed_levels"], [])

    def test_progression_win_requires_bound_counter_and_extraction(self):
        self.configure_progression_completion()
        original = copy.deepcopy(self.value["outcome"])
        for key in ("moves_remaining_evidence", "counter_extraction_evidence"):
            self.value["outcome"] = copy.deepcopy(original)
            self.value["outcome"].pop(key)
            self.assertEqual(self.result()["completed_levels"], [])
        self.value["outcome"] = copy.deepcopy(original)
        self.value["outcome"]["win_frame_evidence"]["sha256"] = "0" * 64
        self.assertEqual(self.result()["completed_levels"], [])

    def test_progression_win_preserves_journal_home_and_source_gates(self):
        self.configure_progression_completion()
        self.value["outcome"]["home_evidence"] = self.blob("Screens/unbound-home.png", b"unbound home")
        self.assertEqual(self.result()["completed_levels"], [])
        self.value["outcome"]["home_evidence"] = self.home
        self.state.update(status="recording", native_ready=True, ended_utc=None)
        self.write_json(self.canonical, self.state)
        self.value["video_sessions"][0]["receipt_sha256"] = self.ref(self.canonical)["sha256"]
        self.assertEqual(self.result()["completed_levels"], [])

    def configure_continue(self):
        self.value["opening"]["moves"] = 0
        self.value["outcome"]["moves_remaining"] = 5
        self.value["accepted_actions"][0].update({"before": {"moves": 0}, "after": {"moves": 5},
                    "move_debit": 0, "move_credit": 5, "credit_kind": "coin_continue", "cost_coins": 900,
                    "move_credit_reason": "Explicit fixture review of +5 credit for900 virtual coins.",
                    "zero_move_reason": "Continue consumes no board move.", "offer_evidence": self.before})

    def test_reviewed_coin_continue_keeps_complete_source_contract(self):
        self.configure_continue()
        self.assertEqual(self.result()["completed_levels"], [1])
        self.value["accepted_actions"][0]["source_segment_at_request"] = self.before["file"]
        self.assertEqual(self.result()["completed_levels"], [])

    def test_continue_rejects_arbitrary_or_malformed_credit(self):
        self.configure_continue()
        original = copy.deepcopy(self.value["accepted_actions"][0])
        for changes in ({"credit_kind": "reward"}, {"cost_coins": 0}, {"cost_coins": True},
                        {"move_credit_reason": " "}, {"move_credit": -5}, {"move_credit": True},
                        {"move_debit": 1}, {"move_credit": 0}, {"after": {"moves": 6}}):
            self.value["accepted_actions"][0] = {**original, **changes}
            with self.subTest(changes=changes):
                self.assertEqual(self.result()["completed_levels"], [])

    def test_continue_offer_must_be_captured_before_input_and_hash_bound(self):
        self.configure_continue()
        action = self.value["accepted_actions"][0]
        for offer in (None, self.home, {**self.before, "sha256": "0" * 64}):
            action["offer_evidence"] = offer
            with self.subTest(offer=offer):
                self.assertEqual(self.result()["completed_levels"], [])
        action["offer_evidence"] = self.before
        self.rows[2]["utc"] = self.t(4)
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])

    def test_continue_cannot_credit_nonzero_moves_or_reuse_offer_before_frontier(self):
        self.configure_continue()
        self.value["opening"]["moves"] = 1
        self.value["accepted_actions"][0].update({"before": {"moves": 1}, "after": {"moves": 6}})
        self.value["outcome"]["moves_remaining"] = 6
        self.assertEqual(self.result()["completed_levels"], [])
        self.configure_continue()
        auditor = NativeCampaignAudit(self.base)
        with self.assertRaisesRegex(ValueError, "frontier"):
            auditor.action(self.value["accepted_actions"][0], {"moves": 0}, self.rows, self.boot, self.target,
                           {}, set(), timestamp(self.t(3)))

    def test_changed_movie_or_terminal_is_excluded(self):
        for ref in (self.movie, self.after):
            path = self.base / ref["file"]
            original = path.read_bytes()
            path.write_bytes(original + b"changed")
            self.assertEqual(self.result()["completed_levels"], [])
            path.write_bytes(original)

    def test_declared_decoded_counter_evidence_cannot_be_missing_or_changed(self):
        frame = self.blob("Screens/decoded_frame.png", b"not a pixel test")
        self.value["outcome"]["moves_remaining_evidence"] = frame
        self.assertEqual(self.result()["completed_levels"], [1])
        (self.base / frame["file"]).write_bytes(b"changed")
        self.assertEqual(self.result()["completed_levels"], [])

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

    def test_scoped_package_metadata_lines_bind_installed_version(self):
        package = self.base / "Package.json"
        self.write_json(package, {"target": self.identity, "package": self.target["package"],
                                 "metadata_lines": ["versionCode=7315 minSdk=29 targetSdk=36",
                                                    "versionName=7315", "installerPackageName=com.android.vending"]})
        self.value["installed_package_evidence"] = self.ref(package)
        self.assertEqual(self.result()["completed_levels"], [1])

    def test_ambiguous_or_conflicting_scoped_package_versions_reject(self):
        package = self.base / "Package.json"
        for lines in (["versionCode=7315", "versionCode=7316"], ["versionCode=7316"]):
            self.write_json(package, {"target": self.identity, "package": self.target["package"],
                                     "versionCode": "7315", "metadata_lines": lines})
            self.value["installed_package_evidence"] = self.ref(package)
            self.assertEqual(self.result()["completed_levels"], [])
    def test_declared_host_creation_identity_must_match_each_epoch_source(self):
        self.target["host_creation_filetime"] = 12345
        self.identity["host_creation_filetime"] = 12345
        package = self.base / "Package.json"
        self.write_json(package, {"target": self.identity, "package": self.target["package"], "versionCode": "7315"})
        self.value["installed_package_evidence"] = self.ref(package)
        self.write_json(self.canonical, self.state)
        self.value["video_sessions"][0]["receipt_sha256"] = self.ref(self.canonical)["sha256"]
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [1])
        self.rows[4]["bluestacks_target"] = {**self.identity, "host_creation_filetime": 98765}
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])

    def add_dedicated_adb_route(self):
        for row in self.rows:
            row["adb_server_port"] = 5047
        self.write_journal()
        self.state["adb_server_port"] = 5047
        self.write_json(self.canonical, self.state)
        self.value["video_sessions"][0].update(adb_server_port=5047, receipt_sha256=self.ref(self.canonical)["sha256"])
        self.value["accepted_actions"][0]["adb_server_port"] = 5047

    def test_named_adb_route_is_bound_to_action_session_and_journal(self):
        self.add_dedicated_adb_route()
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        self.assertEqual(result["level_rows"][0]["sources"][0]["adb_server_port"], 5047)
        self.value["accepted_actions"][0]["adb_server_port"] = 5041
        self.assertEqual(self.result()["completed_levels"], [])

    def test_adb_route_mismatch_inside_action_or_video_cannot_be_hidden(self):
        self.add_dedicated_adb_route()
        self.rows[4]["adb_server_port"] = 5041
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])
        self.rows[4]["adb_server_port"] = 5047
        self.write_journal()
        self.value["video_sessions"][0]["adb_server_port"] = 5041
        self.assertEqual(self.result()["completed_levels"], [])

    def add_zero_input_error_history(self):
        state = {"session": "idle_error", "status": "error", "error": "server exited", "bluestacks_target": self.identity,
                 "started_utc": self.t(12), "ended_utc": self.t(18), "native_ready": False,
                 "pending": {"file": "Video/unrecovered.mp4"}, "segments": []}
        canonical = self.boot / "VideoSessions/idle_error.json"
        self.write_json(canonical, state)
        snapshot = self.base / "IdleErrorSnapshot.json"
        snapshot.write_bytes(canonical.read_bytes())
        item = {"session": "idle_error", "status": "error", "error": "server exited", "receipt": self.relative(canonical),
                "receipt_snapshot": self.relative(snapshot), "receipt_sha256": self.ref(snapshot)["sha256"],
                "pending": state["pending"], "provisional": True, "recovery_complete": False, "segments": [],
                "reviewer": "Root_fixture", "reviewed_input_dispatches": 0,
                "review_basis": "Explicit zero-input server-error interval; no gameplay outcome inferred."}
        self.value["zero_input_source_history"] = [item]
        return item

    def test_zero_input_unresolved_error_is_retained_without_finalizing_it(self):
        self.add_zero_input_error_history()
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        row = result["level_rows"][0]
        self.assertEqual(row["accepted_action_count"], 1)
        history = row["zero_input_source_history"][0]
        self.assertTrue(history["pending_unrecovered"])
        self.assertFalse(history["eligible_action_source"])

    def test_issued_input_prevents_zero_input_error_qualification(self):
        self.add_zero_input_error_history()
        self.rows.append(self.row(phase="before", action_id="unrelated", action="tap", utc=self.t(15)))
        self.write_journal()
        self.assertEqual(self.result()["completed_levels"], [])

    def test_zero_input_error_cannot_be_claimed_as_final_or_accepted_action_source(self):
        item = self.add_zero_input_error_history()
        item["provisional"] = False
        self.assertEqual(self.result()["completed_levels"], [])
        item["provisional"] = True
        self.value["accepted_actions"][0]["video_session"] = "idle_error"
        self.assertEqual(self.result()["completed_levels"], [])

    def test_zero_input_error_cannot_share_a_coverage_source_identity(self):
        item = self.add_zero_input_error_history()
        item["session"] = "fixture_s1"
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

    def add_second_epoch(self):
        old_action = self.value["accepted_actions"][0]
        old_action["after"] = {"moves": 29}
        old_action["target_epoch"] = "old"
        new_target = {**self.target, "boot_id": "fixture_new", "host_pid": 654}
        identity = {key: new_target[key] for key in ("serial", "boot_id", "host_pid")}
        new_boot = self.base / "ADBBlueStacks/Boot_fixture_new"
        refs = {}
        for name in ("before", "after", "home"):
            path = new_boot / "Screens" / (name + ".png")
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes((name + " second-epoch fixture").encode())
            refs[name] = self.ref(path)
        movie = new_boot / "Video/fixture_s2_0001.mp4"
        movie.parent.mkdir(parents=True, exist_ok=True)
        movie.write_bytes(b"second epoch not a codec test")
        segment = {"file": "Video/fixture_s2_0001.mp4", "sha256": self.ref(movie)["sha256"],
                   "bytes": movie.stat().st_size, "ended_utc": self.t(28), "recovered_after_error": False}
        canonical = new_boot / "VideoSessions/fixture_s2.json"
        state = {**self.state, "session": "fixture_s2", "bluestacks_target": identity,
                 "started_utc": self.t(20), "ended_utc": self.t(30), "segments": [segment]}
        self.write_json(canonical, state)
        rows = copy.deepcopy(self.rows)
        for row in rows:
            row["bluestacks_target"] = identity
            row["utc"] = self.t(int(row["utc"][17:19]) + 20)
            if row.get("session") == "fixture_s1": row["session"] = "fixture_s2"
            if row.get("action_id") == "a1": row["action_id"] = "a2"
            if str(row.get("label", "")).startswith("raw"): row["label"] = row["label"].replace("raw", "raw2")
            if row.get("file") == self.segment["file"]: row["file"] = segment["file"]
            if row.get("phase") == "capture":
                name = Path(row["file"]).stem
                row["sha256"] = refs[name]["sha256"]
        (new_boot / "Actions.jsonl").write_text("\n".join(json.dumps(row) for row in rows) + "\n", encoding="utf-8")
        package = self.base / "PackageSecondEpoch.json"
        self.write_json(package, {"target": identity, "package": self.target["package"], "versionCode": "7315"})
        self.value["target_epochs"] = [
            {"epoch_id": "old", "target": self.target, "installed_package_evidence": self.value["installed_package_evidence"]},
            {"epoch_id": "new", "target": new_target, "installed_package_evidence": self.ref(package)}]
        self.value["opening"]["target_epoch"] = "old"
        self.value["video_sessions"][0]["target_epoch"] = "old"
        self.value["video_sessions"].append({"session": "fixture_s2", "target_epoch": "new", "status": "stopped",
                                           "receipt": self.relative(canonical), "receipt_sha256": self.ref(canonical)["sha256"],
                                           "segments": [{**segment, "file": self.relative(movie)}]})
        new_action = {**copy.deepcopy(old_action), "action_id": "a2", "label": "raw2", "target_epoch": "new",
                      "request_utc": self.t(23), "dispatch_receipt_utc": self.t(24), "after_receipt_utc": self.t(26),
                      "before": {"moves": 29}, "after": {"moves": 28, "crates": 0}, "video_session": "fixture_s2",
                      "before_evidence": refs["before"], "after_evidence": refs["after"],
                      "source_segment_at_request": self.relative(movie)}
        self.value["accepted_actions"].append(new_action)
        self.value["outcome"].update({"moves_remaining": 28, "terminal_evidence": refs["after"],
                                      "home_evidence": refs["home"], "terminal_target_epoch": "new", "home_target_epoch": "new"})

    def test_explicit_cross_epoch_attempt_preserves_old_and_new_target_bindings(self):
        self.add_second_epoch()
        result = self.result()
        self.assertEqual(result["completed_levels"], [1], result["level_rows"])
        row = result["level_rows"][0]
        self.assertEqual(row["accepted_action_count"], 2)
        self.assertEqual(row["target_epochs"], ["old", "new"])
        self.assertEqual(row["action_refs"], [{"boot_id": "fixture", "action_id": "a1"},
                                            {"boot_id": "fixture_new", "action_id": "a2"}])
        self.assertEqual(self.value["target"]["host_pid"], 987)

    def test_cross_epoch_missing_wrong_or_unversioned_bindings_reject(self):
        self.add_second_epoch()
        original = copy.deepcopy(self.value)
        for mutate in (lambda: self.value["accepted_actions"][1].pop("target_epoch"),
                       lambda: self.value["accepted_actions"][1].update(target_epoch="old"),
                       lambda: self.value["video_sessions"][1].update(target_epoch="old"),
                       lambda: self.value["outcome"].pop("home_target_epoch"),
                       lambda: self.value["target_epochs"][1].update(installed_package_evidence=self.value["installed_package_evidence"])):
            self.value = copy.deepcopy(original)
            mutate()
            self.assertEqual(self.result()["completed_levels"], [])

    def test_new_epoch_does_not_silently_reset_move_budget(self):
        self.add_second_epoch()
        self.value["accepted_actions"][1]["before"]["moves"] = 30
        self.value["accepted_actions"][1]["after"]["moves"] = 29
        self.assertEqual(self.result()["completed_levels"], [])

    def test_interrupted_attempt_retained_separately_without_completed_promotion(self):
        prior = {"schema_version": 1, "study_id": "offline_fixture", "level": 1, "attempt_number": 1,
                 "status": "interrupted", "completion_eligible": False,
                 "target": {**self.target, "boot_id": "old_interrupted"},
                 "accepted_actions": [{"action_id": "past_input"}],
                 "source_history": {"status": "error", "pending": "third segment"}}
        path = self.base / "ADBBlueStacks/NativeCampaign/Attempts/L001_A01_Interrupted.json"
        self.write_json(path, prior)
        self.value.update(attempt_number=2, prior_attempts=[self.ref(path)])
        result = self.result()
        self.assertEqual(result["completed_levels"], [1])
        row = result["level_rows"][0]
        self.assertEqual(row["accepted_action_count"], 1)
        self.assertEqual(row["prior_attempts"][0]["status"], "interrupted")
        self.assertFalse(row["prior_attempts"][0]["eligible_completed"])
        path.write_bytes(path.read_bytes() + b"changed")
        self.assertEqual(self.result()["completed_levels"], [])

    def test_completed_or_reused_prior_attempt_is_rejected(self):
        prior = {"schema_version": 1, "study_id": "offline_fixture", "level": 1, "attempt_number": 2,
                 "status": "interrupted", "completion_eligible": False, "target": self.target}
        path = self.base / "Prior.json"
        self.write_json(path, prior)
        self.value.update(attempt_number=2, prior_attempts=[self.ref(path)])
        self.assertEqual(self.result()["completed_levels"], [])
        prior.update(attempt_number=1, status="completed", completion_eligible=True)
        self.write_json(path, prior)
        self.value["prior_attempts"] = [self.ref(path)]
        self.assertEqual(self.result()["completed_levels"], [])


if __name__ == "__main__":
    unittest.main()
