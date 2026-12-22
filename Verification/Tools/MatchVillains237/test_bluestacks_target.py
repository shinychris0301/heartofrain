"""Mocked host/guest guard regressions. These are not emulator or Unity tests."""
import contextlib
import copy
import datetime as dt
import importlib.util
import io
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import bluestacks_target as B

SPEC = importlib.util.spec_from_file_location("observe_bluestacks_tests", HERE / "observe.py")
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)
BOOT = "c00e1ce4-4cc3-4777-bdb3-76cf187de832"
IMAGE = r"C:\Program Files\BlueStacks_polar\HD-Player.exe"
CREATED = 134386695917392675
SESSION = "20261109T060000_123456789"
GAME_FOCUS = "mCurrentFocus=Window{123 u0 com.goodjobgames.matchvillains/com.unity3d.player.UnityPlayerActivity}"


class GuardFixture(unittest.TestCase):
    def setUp(self):
        self.cache = (M.ROOT / ".verification-cache/MatchVillains237/BlueStacksGuardTests").resolve()
        self.cache.mkdir(parents=True, exist_ok=True)
        self.tmp = tempfile.TemporaryDirectory(dir=self.cache)
        self.root = Path(self.tmp.name).resolve()
        self.hold = self.root / "hold.json"
        self.target = B.BlueStacksTarget("127.0.0.1:6610", 18760, IMAGE, CREATED, BOOT, self.hold)
        self.release()
        self.host = patch.object(B, "process_identity", return_value={"image": IMAGE, "creation_filetime": CREATED})
        self.listener = patch.object(B, "listener_owners", return_value=[18760])
        self.host_mock = self.host.start()
        self.listener_mock = self.listener.start()
        self.raw = Mock(side_effect=self.raw_response)
        self.actual_boot = BOOT

    def raw_response(self, *args, **kwargs):
        if args == ("get-state",):
            return b"device\n"
        if args == ("shell", "cat", "/proc/sys/kernel/random/boot_id"):
            return self.actual_boot.encode() + b"\n"
        raise AssertionError("Unexpected mock ADB command: " + repr(args))

    def release(self, **changes):
        data = {"state": "RELEASED", "target_serial": "127.0.0.1:6610", "boot_id": BOOT,
                "host_pid": 18760, "guest_capture_allowed": True, "guest_input_allowed": True}
        data.update(changes)
        self.hold.write_text(json.dumps(data), encoding="utf-8")

    def tearDown(self):
        self.host.stop()
        self.listener.stop()
        self.assertTrue(self.root.is_relative_to(self.cache) and self.root != self.cache)
        self.tmp.cleanup()


class TargetGuards(GuardFixture):
    def test_dedicated_adb_route_changes_only_the_explicit_server_selector(self):
        with patch.multiple(M,ADB=Path("adb.exe"),SERIAL="127.0.0.1:6610",ADB_SERVER_PORT=5041):
            self.assertEqual(M.adb_command("shell","cat","/proc/sys/kernel/random/boot_id"),
                             ["adb.exe","-P","5041","-s","127.0.0.1:6610","shell","cat","/proc/sys/kernel/random/boot_id"])
        with patch.multiple(M,ADB=Path("adb.exe"),SERIAL="127.0.0.1:6610",ADB_SERVER_PORT=None):
            self.assertEqual(M.adb_command("get-state"),["adb.exe","-s","127.0.0.1:6610","get-state"])

    def test_dedicated_state_path_never_adopts_the_default_route_receipt(self):
        with patch.multiple(M,BLUESTACKS=self.target,OUT=self.root,ADB_SERVER_PORT=5041):
            self.assertTrue(M.video_state_path().name.endswith("_adb5041.json"))
        with patch.multiple(M,BLUESTACKS=self.target,OUT=self.root,ADB_SERVER_PORT=None):
            self.assertTrue(M.video_state_path().name.endswith(BOOT+".json"))

    def test_mismatched_recording_server_route_is_rejected(self):
        state=dict(bluestacks_target=self.target.record(),session=SESSION,segments=[],pending=None)
        with patch.multiple(M,BLUESTACKS=self.target,ADB_SERVER_PORT=5041):
            with self.assertRaisesRegex(RuntimeError,"server route"):M.validate_bluestacks_state(state)
            state["adb_server_port"]=5041
            M.validate_bluestacks_state(state)

    def test_explicit_matching_epoch(self):
        self.target.verify(self.raw)
        self.assertEqual([call.args for call in self.raw.call_args_list],
                         [("get-state",), ("shell", "cat", "/proc/sys/kernel/random/boot_id")])

    def test_reject_non_loopback_or_malformed_serials(self):
        for serial in ("emulator-5554", "localhost:6610", "0.0.0.0:6610", "127.0.0.1:0",
                       "127.0.0.1:65536", "127.0.0.1:06610", "127.0.0.2:6610"):
            with self.subTest(serial=serial), self.assertRaises(ValueError):
                B.BlueStacksTarget(serial, 18760, IMAGE, CREATED, BOOT, self.hold)

    def test_reject_incomplete_host_or_boot_binding(self):
        for changes in ({"host_pid": 0}, {"host_creation_filetime": 0}, {"host_image": "HD-Player.exe"},
                        {"host_image": r"C:\Program Files\Other.exe"}, {"boot_id": "auto"}):
            data = dict(serial=self.target.serial, host_pid=18760, host_image=IMAGE,
                        host_creation_filetime=CREATED, boot_id=BOOT, hold_file=self.hold)
            data.update(changes)
            with self.subTest(changes=changes), self.assertRaises(ValueError):
                B.BlueStacksTarget(**data)

    def test_active_hold_blocks_before_host_or_guest_probe(self):
        self.release(state="PRIVATE_AUTHENTICATION_PENDING", guest_capture_allowed=False)
        with self.assertRaisesRegex(RuntimeError, "hold blocks"):
            self.target.verify(self.raw)
        self.host_mock.assert_not_called()
        self.raw.assert_not_called()

    def test_missing_or_malformed_hold_fails_closed(self):
        self.hold.unlink()
        with self.assertRaises(RuntimeError):
            self.target.verify(self.raw)
        self.hold.write_text("broken", encoding="utf-8")
        with self.assertRaises(RuntimeError):
            self.target.verify(self.raw)
        self.raw.assert_not_called()

    def test_release_must_match_epoch_and_allow_both_operations(self):
        for changes in ({"target_serial": "127.0.0.1:6620"}, {"boot_id": "other"}, {"host_pid": 1},
                        {"guest_input_allowed": False}, {"guest_capture_allowed": "true"}):
            self.release(**changes)
            with self.subTest(changes=changes), self.assertRaises(RuntimeError):
                self.target.verify(self.raw)
        self.raw.assert_not_called()

    def test_process_image_or_one_tick_creation_change_rejected_before_guest(self):
        for identity in ({"image": r"C:\Other\HD-Player.exe", "creation_filetime": CREATED},
                         {"image": IMAGE, "creation_filetime": CREATED + 1}):
            self.host_mock.return_value = identity
            with self.subTest(identity=identity), self.assertRaises(RuntimeError):
                self.target.verify(self.raw)
        self.raw.assert_not_called()

    def test_listener_must_have_one_exact_owner(self):
        for owners in ([], [1], [18760, 18760], [18760, 1]):
            self.listener_mock.return_value = owners
            with self.subTest(owners=owners), self.assertRaises(RuntimeError):
                self.target.verify(self.raw)
        self.raw.assert_not_called()

    def test_guest_boot_change_is_not_adopted(self):
        self.actual_boot = "e08679de-62aa-4cc6-9ffa-9b5ee9c32368"
        with self.assertRaisesRegex(RuntimeError, "boot changed"):
            self.target.verify(self.raw)
        self.assertEqual(self.target.boot_id, BOOT)

    def test_same_epoch_cleanup_is_available_during_hold(self):
        self.release(state="PRIVATE_AUTHENTICATION_PENDING", guest_input_allowed=False)
        self.target.verify(self.raw, cleanup=True)
        self.assertEqual(self.raw.call_count, 2)


class ObserverGuards(GuardFixture):
    def setUp(self):
        super().setUp()
        self.out = self.root / "campaign"
        self.out.mkdir()
        self.globals = patch.multiple(M, BLUESTACKS=self.target, SERIAL=self.target.serial, DEVICE=None,
                                      INDEX=None, AVD=None, OUT=self.out, BASE_OUT=self.root,
                                      ALLOW_STORE_CAPTURE=False)
        self.globals.start()
        self.focus = GAME_FOCUS
        self.commands = []
        self.raw_patch = patch.object(M, "raw_run", side_effect=self.adb)
        self.raw_mock = self.raw_patch.start()
        self.state = {"session": SESSION, "bluestacks_target": self.target.record(), "segments": [],
                      "pending": {"remote": "/sdcard/Download/MV237_" + SESSION + "_0001.mp4",
                                  "file": "Video/MV237_" + SESSION + "_0001.mp4"},
                      "status": "recording", "native_ready": True, "native_pid": 901,
                      "segment_launch_monotonic": M.time.monotonic(),
                      "health_utc": dt.datetime.now(dt.timezone.utc).isoformat()}

    def tearDown(self):
        self.raw_patch.stop()
        self.globals.stop()
        super().tearDown()

    def adb(self, *args, **kwargs):
        self.commands.append(args)
        if args == ("shell", "dumpsys", "window"):
            return self.focus.encode()
        if args == ("shell", "pidof", "screenrecord"):
            return b"901\n"
        if args == ("shell", "cat", "/proc/901/cmdline"):
            return b"\0".join([b"screenrecord", b"--time-limit", b"170", b"--bit-rate", b"4000000",
                                self.state["pending"]["remote"].encode()]) + b"\0"
        if args[:2] == ("shell", "input") or args[:3] == ("shell", "kill", "-2"):
            return b""
        return self.raw_response(*args, **kwargs)

    def save_state(self):
        M.video_state_path().write_text(json.dumps(self.state), encoding="utf-8")

    def test_exact_game_focus_uses_full_window_query(self):
        M.foreground()
        self.assertIn(("shell", "dumpsys", "window"), self.commands)

    def test_missing_null_ambiguous_or_auth_focus_does_not_fall_back(self):
        for focus in ("", "mCurrentFocus=null", GAME_FOCUS + "\n" + GAME_FOCUS,
                      "mCurrentFocus=Window{u0 com.android.vending/.AuthActivity}",
                      "mCurrentFocus=Window{u0 com.goodjobgames.matchvillains/.OtherActivity}"):
            self.focus = focus
            with self.subTest(focus=focus), self.assertRaises(RuntimeError):
                M.foreground()
        self.assertNotIn(("shell", "dumpsys", "activity", "activities"), self.commands)

    def test_screenshot_discarded_when_epoch_changes_during_capture(self):
        def capture_adb(*args, **kwargs):
            if args[:3] == ("shell", "screencap", "-p"):
                return b""
            if args[:2] == ("exec-out", "cat"):
                self.actual_boot = "e08679de-62aa-4cc6-9ffa-9b5ee9c32368"
                return b"\x89PNG\r\n\x1a\nstubIEND\x00\x00"
            return self.adb(*args, **kwargs)
        self.raw_mock.side_effect = capture_adb
        with self.assertRaisesRegex(RuntimeError, "boot changed"):
            M.capture("must_discard")
        self.assertEqual(list(self.out.rglob("*.png")), [])

    def test_direct_capture_uses_guest_png_without_a_staged_file(self):
        pixels = b"\x89PNG\r\n\x1a\nexampleIEND"
        def direct(*args, **kwargs):
            if args == ("exec-out","screencap","-p"):
                return pixels
            return self.adb(*args, **kwargs)
        self.raw_mock.side_effect = direct
        self.assertEqual(Path(M.capture("direct", direct_transfer=True)).read_bytes(), pixels)
        self.assertFalse(any(call.args[:2] == ("shell","screencap") for call in self.raw_mock.call_args_list))

    def test_direct_capture_rechecks_focus_before_retrying_failed_transfer(self):
        def failed(*args, **kwargs):
            if args == ("exec-out","screencap","-p"):
                self.focus = "mCurrentFocus=Window{u0 com.android.vending/.AuthActivity}"
                raise RuntimeError("screenshot transfer timed out")
            return self.adb(*args, **kwargs)
        self.raw_mock.side_effect = failed
        with self.assertRaises(RuntimeError):
            M.capture("no_retry", direct_transfer=True)
        self.assertFalse(any(call.args[:2] == ("shell","screencap") for call in self.raw_mock.call_args_list))
        self.assertEqual(list(self.out.rglob("*.png")), [])

    def test_incomplete_direct_capture_retries_the_read_and_preserves_input_history(self):
        pixels = b"\x89PNG\r\n\x1a\nexampleIEND"
        def partial(*args, **kwargs):
            if args == ("exec-out","screencap","-p"):
                return b"partial"
            if args[:2] == ("shell","screencap"):
                return b""
            if args[:2] == ("exec-out","cat"):
                return pixels
            return self.adb(*args, **kwargs)
        self.raw_mock.side_effect = partial
        self.assertEqual(Path(M.capture("retry", direct_transfer=True)).read_bytes(), pixels)
        self.assertEqual(sum(call.args[:2] == ("shell","screencap") for call in self.raw_mock.call_args_list), 1)
        self.assertFalse(any(call.args[:2] == ("shell","input") for call in self.raw_mock.call_args_list))

    def test_native_rgba_roundtrips_to_the_exact_android_buffer(self):
        from PIL import Image
        from native_rgba_capture import EXPECTED, HEADER
        header = HEADER.pack(*EXPECTED)
        android = header + bytes((37, 62, 178, 255)) * (900 * 1600)
        def direct(*args, **kwargs):
            return android if args == ("exec-out", "screencap") else self.adb(*args, **kwargs)
        self.raw_mock.side_effect = direct
        with patch.object(M, "ADB_SERVER_PORT", 5047), patch.dict(M.os.environ, MV237_NATIVE_RGBA="1"):
            path = Path(M.capture("raw", direct_transfer=True))
        with Image.open(path) as picture:
            self.assertEqual(header + picture.convert("RGBA").tobytes(), android)
        capture = json.loads((self.out / "Actions.jsonl").read_text().splitlines()[-1])
        self.assertEqual(capture["capture_method"], "exec_out_screencap_rgba")
        self.assertEqual(capture["native_sha256"], M.hashlib.sha256(android).hexdigest())

    def test_unsupported_native_format_is_rejected_and_rechecks_focus(self):
        from native_rgba_capture import EXPECTED, HEADER, encode
        header = HEADER.pack(*EXPECTED)
        opaque = bytes((83, 91, 14, 255)) * (900 * 1600)
        for invalid in (header + opaque[:-4], HEADER.pack(900, 1600, 5, 1) + opaque,
                        HEADER.pack(900, 1600, 1, 0) + opaque, header + opaque[:-1] + bytes([0])):
            with self.assertRaises(ValueError):
                encode(invalid)
        def failed(*args, **kwargs):
            if args == ("exec-out", "screencap"):
                self.focus = "mCurrentFocus=Window{u0 com.android.vending/.AuthActivity}"
                return b"partial"
            return self.adb(*args, **kwargs)
        self.raw_mock.side_effect = failed
        with patch.object(M, "ADB_SERVER_PORT", 5047), patch.dict(M.os.environ, MV237_NATIVE_RGBA="1"):
            with self.assertRaises(RuntimeError):
                M.capture("lost_focus", direct_transfer=True)
        self.assertEqual(list(self.out.rglob("*.png")), [])
        self.assertFalse(any(call.args[:2] == ("shell", "screencap") for call in self.raw_mock.call_args_list))

    def test_cleanup_command_allowlist_rejects_pull_or_arbitrary_shell(self):
        for command in (("pull", "/sdcard/a", "a"), ("shell", "input", "tap", 1, 2),
                        ("shell", "kill", "-9", 901)):
            with self.subTest(command=command), self.assertRaises(RuntimeError):
                M.cleanup_run(*command)
        self.assertEqual(self.commands, [])

    def test_cleanup_never_signals_changed_epoch(self):
        self.actual_boot = "e08679de-62aa-4cc6-9ffa-9b5ee9c32368"
        with self.assertRaises(RuntimeError):
            M.cleanup_run("shell", "kill", "-2", 901)
        self.assertNotIn(("shell", "kill", "-2", 901), self.commands)

    def test_screenrecord_requires_exact_argv(self):
        remote = self.state["pending"]["remote"]
        exact = b"\0".join([b"screenrecord", b"--time-limit", b"170", b"--bit-rate", b"4000000", remote.encode()]) + b"\0"
        with patch.object(M, "cleanup_run", side_effect=[b"901", exact]):
            self.assertEqual(M.owned_screenrecord_pids(remote), [901])
        for bad in (exact + b"extra\0", exact.replace(b"170", b"171"), exact.replace(b"screenrecord", b"other")):
            with self.subTest(argv=bad), patch.object(M, "cleanup_run", side_effect=[b"901", bad]):
                self.assertEqual(M.owned_screenrecord_pids(remote), [])

    def test_reused_native_pid_is_not_signaled(self):
        with patch.object(M, "owned_screenrecord_pids", side_effect=[[901], [], []]), patch.object(M, "cleanup_run") as cleanup:
            M.finish_owned_recording(self.state["pending"]["remote"])
        cleanup.assert_not_called()

    def test_auth_hold_prevents_segment_pull_or_deletion(self):
        self.release(state="PRIVATE_AUTHENTICATION_PENDING", guest_capture_allowed=False)
        with patch.object(M, "finish_owned_recording") as finish, self.assertRaises(RuntimeError):
            M.retrieve_segment(self.state["pending"])
        finish.assert_not_called()
        self.assertEqual(self.commands, [])

    def test_bad_binding_or_pending_paths_are_rejected(self):
        for change in ({"bluestacks_target": {}}, {"session": "bad"}, {"segments": "bad"},
                       {"pending": {}}, {"pending": {"remote": "/sdcard/private", "file": "../../elsewhere"}}):
            state = copy.deepcopy(self.state)
            state.update(change)
            with self.subTest(change=change), self.assertRaises(RuntimeError):
                M.validate_bluestacks_state(state)

    def test_live_native_recording_is_required(self):
        self.save_state()
        with patch.object(M, "owned_screenrecord_pids", return_value=[901]):
            M.require_bluestacks_recording()
        for change in ({"native_ready": False}, {"status": "stopped"}, {"native_pid": None},
                       {"health_utc": (dt.datetime.now(dt.timezone.utc) - dt.timedelta(seconds=10)).isoformat()}):
            original = copy.deepcopy(self.state)
            self.state.update(change)
            self.save_state()
            with self.subTest(change=change), patch.object(M, "owned_screenrecord_pids", return_value=[901]), self.assertRaises(RuntimeError):
                M.require_bluestacks_recording()
            self.state = original

    def test_missing_native_recorder_blocks_input(self):
        self.save_state()
        with patch.object(M, "owned_screenrecord_pids", return_value=[]), self.assertRaises(RuntimeError):
            M.dispatch_bluestacks_input("shell", "input", "tap", 1, 2)
        self.assertFalse(any(command[:2] == ("shell", "input") for command in self.commands))

    def test_focus_loss_during_recording_validation_blocks_dispatch(self):
        self.save_state()
        def ownership(_):
            self.focus = "mCurrentFocus=Window{u0 com.android.vending/.AuthActivity}"
            return [901]
        with patch.object(M, "owned_screenrecord_pids", side_effect=ownership), self.assertRaises(RuntimeError):
            M.dispatch_bluestacks_input("shell", "input", "tap", 1, 2)
        self.assertFalse(any(command[:2] == ("shell", "input") for command in self.commands))

    def test_final_focus_sample_is_adjacent_to_transport(self):
        self.save_state()
        with patch.object(M, "owned_screenrecord_pids", return_value=[901]):
            M.dispatch_bluestacks_input("shell", "input", "tap", 1, 2)
        self.assertEqual(self.commands[-2:], [("shell", "dumpsys", "window"), ("shell", "input", "tap", 1, 2)])

    def test_near_cap_swipe_is_blocked_before_transport(self):
        self.state["segment_launch_monotonic"] = M.time.monotonic() - 169.5
        self.save_state()
        with patch.object(M, "owned_screenrecord_pids", return_value=[901]), \
                self.assertRaisesRegex(RuntimeError, "segment headroom"):
            M.dispatch_bluestacks_input("shell", "input", "swipe", 1, 2, 3, 4, 3000)
        self.assertFalse(any(command[:2] == ("shell", "input") for command in self.commands))

    def test_headroom_includes_swipe_wait_and_bounded_after_capture(self):
        tap = M.bluestacks_input_budget(("shell", "input", "tap", 1, 2), 2)
        swipe = M.bluestacks_input_budget(("shell", "input", "swipe", 1, 2, 3, 4, 3000), 2)
        drag = M.bluestacks_input_budget(("shell", "input", "draganddrop", 1, 2, 3, 4, 3000), 2)
        mouse = M.bluestacks_input_budget(("shell", "input", "mouse", "swipe", 1, 2, 3, 4, 3000), 2)
        longer_wait = M.bluestacks_input_budget(("shell", "input", "swipe", 1, 2, 3, 4, 3000), 60)
        self.assertEqual(tap, (3, 52))
        self.assertEqual(swipe, (6, 55))
        self.assertEqual(drag, swipe)
        self.assertEqual(mouse, swipe)
        with self.assertRaisesRegex(RuntimeError, "gesture duration"):
            M.bluestacks_input_budget(("shell", "input", "draganddrop", 1, 2, 3, 4, 3001), 2)
        self.assertEqual(longer_wait[1] - swipe[1], 58)
        self.assertGreaterEqual(swipe[1] - swipe[0] - 2, 33)

    def test_missing_invalid_or_future_segment_clock_fails_closed(self):
        for value in (None, True, float("nan"), float("inf"), M.time.monotonic() + 10):
            state = copy.deepcopy(self.state)
            state["segment_launch_monotonic"] = value
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                M.require_bluestacks_headroom(state, 1)
        with self.assertRaises(RuntimeError):
            M.require_bluestacks_headroom({}, 1)

    def test_swipe_transport_has_bounded_timeout(self):
        self.save_state()
        with patch.object(M, "owned_screenrecord_pids", return_value=[901]):
            M.dispatch_bluestacks_input("shell", "input", "swipe", 1, 2, 3, 4, 3000)
        self.assertEqual(self.raw_mock.call_args.kwargs["timeout"], 6)

    def test_video_focus_failure_stops_owned_capture_without_automatic_pull(self):
        child = Mock()
        child.poll.return_value = None
        with patch.object(M, "foreground", side_effect=[None, None, RuntimeError("focus lost")]), \
                patch.object(M, "save_video_state") as save, patch.object(M, "log"), \
                patch.object(M, "run", side_effect=[b"", b"901"]), \
                patch.object(M.subprocess, "Popen", return_value=child), \
                patch.object(M, "owned_screenrecord_pids", return_value=[901]), \
                patch.object(M, "finish_owned_recording") as finish, \
                patch.object(M, "recover_pending") as recover, patch.object(M.time, "sleep"):
            M.video_worker("mock", SESSION)
        finish.assert_called_once_with(self.state["pending"]["remote"])
        recover.assert_not_called()
        final = save.call_args.args[0]
        self.assertEqual(final["status"], "error")
        self.assertTrue(final["requires_manual_recovery"])
        self.assertIsNotNone(final["pending"])
        child.wait.assert_called_once_with(timeout=5)

    def test_natural_cap_waits_for_owned_client_zero_exit(self):
        self.state["segment_launch_monotonic"] = 10.
        child = Mock();child.wait.return_value = 0
        with patch.object(M.time,"monotonic",return_value=180.5), patch.object(M,"run",return_value=b""):
            result = M.observe_bluestacks_natural_cap(child,self.state)
        self.assertEqual(result["elapsed_host_monotonic_seconds"],170.5)
        self.assertEqual(result["adb_exit_code"],0)
        child.wait.assert_called_once_with(timeout=3)

    def test_early_native_disappearance_is_not_a_cap(self):
        self.state["segment_launch_monotonic"] = 10.
        child = Mock()
        with patch.object(M.time,"monotonic",return_value=179.99):
            self.assertIsNone(M.observe_bluestacks_natural_cap(child,self.state))
        child.wait.assert_not_called()
        self.assertEqual(self.commands,[])

    def test_invalid_cap_clock_is_not_adopted(self):
        child = Mock()
        for launch in (None,True,float("nan"),float("inf"),181.):
            self.state["segment_launch_monotonic"] = launch
            with self.subTest(launch=launch), patch.object(M.time,"monotonic",return_value=180.):
                self.assertIsNone(M.observe_bluestacks_natural_cap(child,self.state))
        child.wait.assert_not_called()
        self.assertEqual(self.commands,[])

    def test_another_native_recorder_is_not_a_cap_race(self):
        self.state["segment_launch_monotonic"] = 10.
        child = Mock()
        with patch.object(M.time,"monotonic",return_value=181.), patch.object(M,"run",return_value=b"902\n"):
            self.assertIsNone(M.observe_bluestacks_natural_cap(child,self.state))
        child.wait.assert_not_called()

    def test_nonzero_or_timeout_client_exit_remains_error(self):
        self.state["segment_launch_monotonic"] = 10.
        for outcome in (1,M.subprocess.TimeoutExpired("owned adb",3)):
            child = Mock()
            if isinstance(outcome,Exception):child.wait.side_effect = outcome
            else:child.wait.return_value = outcome
            with self.subTest(outcome=outcome), patch.object(M.time,"monotonic",return_value=181.), \
                    patch.object(M,"run",return_value=b""):
                self.assertIsNone(M.observe_bluestacks_natural_cap(child,self.state))

    def test_changed_epoch_blocks_cap_before_client_wait(self):
        self.state["segment_launch_monotonic"] = 10.
        self.actual_boot = "00000000-0000-0000-0000-000000000000"
        child = Mock()
        with patch.object(M.time,"monotonic",return_value=181.), self.assertRaisesRegex(RuntimeError,"boot changed"):
            M.observe_bluestacks_natural_cap(child,self.state)
        child.wait.assert_not_called()

    def test_cap_identity_is_checked_after_client_wait(self):
        self.state["segment_launch_monotonic"] = 10.
        target = Mock();target.verify.side_effect = [None,RuntimeError("epoch changed during wait")]
        child = Mock();child.wait.return_value = 0
        with patch.object(M,"BLUESTACKS",target), patch.object(M.time,"monotonic",return_value=181.), \
                patch.object(M,"run",return_value=b""), self.assertRaisesRegex(RuntimeError,"epoch changed during wait"):
            M.observe_bluestacks_natural_cap(child,self.state)
        child.wait.assert_called_once_with(timeout=3)

    def test_worker_finalizes_natural_cap_without_relabeling_other_errors(self):
        child = Mock();child.poll.side_effect = [None,0];child.wait.return_value = 0;child.returncode = 0
        cap = {"declared_limit_seconds":170,"adb_exit_code":0}
        def retrieved(_):
            (self.out/("StopVideo_"+SESSION)).write_text("stop",encoding="utf-8")
            return {"file":self.state["pending"]["file"],"sha256":"mock"}
        with patch.object(M,"foreground"), patch.object(M,"save_video_state") as save, patch.object(M,"log"), \
                patch.object(M,"run",side_effect=[b"",b"901"]), patch.object(M.subprocess,"Popen",return_value=child), \
                patch.object(M,"owned_screenrecord_pids",side_effect=[[901],[]]), \
                patch.object(M,"observe_bluestacks_natural_cap",return_value=cap), \
                patch.object(M,"retrieve_segment",side_effect=retrieved), patch.object(M.time,"sleep"):
            M.video_worker("mock",SESSION)
        final = save.call_args.args[0]
        self.assertEqual(final["status"],"stopped")
        self.assertIsNone(final["pending"])
        self.assertEqual(final["natural_cap_observations"],[cap])
        self.assertNotIn("error",final)

    def test_repeated_state_publication_failure_cannot_skip_cleanup(self):
        events = []
        saves = 0
        child = Mock()
        child.poll.return_value = None
        child.wait.side_effect = lambda **kwargs: events.append("reap")

        def save(_):
            nonlocal saves
            saves += 1
            events.append("save")
            if saves >= 4:
                raise OSError("state publication unavailable")

        with patch.object(M, "foreground"), patch.object(M, "save_video_state", side_effect=save), \
                patch.object(M, "log"), patch.object(M, "run", side_effect=[b"", b"901"]), \
                patch.object(M.subprocess, "Popen", return_value=child), \
                patch.object(M, "owned_screenrecord_pids", return_value=[901]), \
                patch.object(M, "finish_owned_recording", side_effect=lambda _: events.append("cleanup")), \
                patch.object(M.time, "sleep"):
            M.video_worker("mock", SESSION)
        self.assertEqual(events[3:7], ["save", "cleanup", "reap", "save"])
        fallback = json.loads((self.out / "PublicationFailures" / (SESSION + ".json")).read_text())
        self.assertEqual(fallback["error"], "state publication unavailable")
        self.assertTrue(fallback["publication_errors"])
        self.assertFalse(fallback["native_ready"])
        child.kill.assert_not_called()

    def test_repeated_log_failure_cannot_skip_cleanup(self):
        events = []
        logs = 0
        child = Mock()
        child.poll.return_value = None

        def log(_):
            nonlocal logs
            logs += 1
            events.append("log")
            if logs >= 2:
                raise OSError("action journal unavailable")

        with patch.object(M, "foreground"), patch.object(M, "save_video_state"), \
                patch.object(M, "log", side_effect=log), patch.object(M, "run", side_effect=[b"", b"901"]), \
                patch.object(M.subprocess, "Popen", return_value=child), \
                patch.object(M, "owned_screenrecord_pids", return_value=[901]), \
                patch.object(M, "finish_owned_recording", side_effect=lambda _: events.append("cleanup")), \
                patch.object(M.time, "sleep"):
            M.video_worker("mock", SESSION)
        self.assertEqual(events[:3], ["log", "log", "cleanup"])
        fallback = json.loads((self.out / "PublicationFailures" / (SESSION + ".json")).read_text())
        self.assertEqual(fallback["error"], "action journal unavailable")
        child.wait.assert_called_once_with(timeout=5)

    def test_original_cleanup_and_child_wait_errors_are_all_preserved(self):
        child = Mock()
        child.poll.return_value = None
        child.wait.side_effect = RuntimeError("owned ADB child did not exit")
        with patch.object(M, "foreground", side_effect=[None, None, RuntimeError("focus lost")]), \
                patch.object(M, "save_video_state") as save, patch.object(M, "log"), \
                patch.object(M, "run", side_effect=[b"", b"901"]), \
                patch.object(M.subprocess, "Popen", return_value=child), \
                patch.object(M, "owned_screenrecord_pids", return_value=[901]), \
                patch.object(M, "finish_owned_recording", side_effect=RuntimeError("epoch changed")), \
                patch.object(M.time, "sleep"):
            M.video_worker("mock", SESSION)
        final = save.call_args.args[0]
        self.assertEqual(final["error"], "focus lost")
        self.assertEqual(final["owned_cleanup_error"], "epoch changed")
        self.assertEqual(final["adb_child_wait_error"], "owned ADB child did not exit")
        child.kill.assert_not_called()
        child.terminate.assert_not_called()

    def test_total_publication_failure_does_not_replace_original_error(self):
        state = copy.deepcopy(self.state)
        state.update(status="error", error="original native failure")
        with patch.object(M, "save_video_state", side_effect=OSError("state unavailable")), \
                patch.object(M, "log", side_effect=OSError("journal unavailable")), \
                patch.object(M, "write_video_receipt", side_effect=OSError("fallback unavailable")), \
                contextlib.redirect_stderr(io.StringIO()) as stderr:
            M.publish_bluestacks_final_state(state)
        self.assertEqual(state["error"], "original native failure")
        self.assertIn("fallback receipt", [row["operation"] for row in state["publication_errors"]])
        self.assertIn("original native failure", stderr.getvalue())

    def test_video_state_and_actions_are_in_separate_boot_directory(self):
        self.assertIn("bluestacks_" + BOOT, M.video_state_path().name)
        M.log({"phase": "mock"})
        row = json.loads((self.out / "Actions.jsonl").read_text())
        self.assertEqual(row["bluestacks_target"], self.target.record())

    def test_loopback_physical_mode_rejected_before_guest_calls(self):
        with patch.multiple(M, BLUESTACKS=None, DEVICE="SM-S942B"), self.assertRaises(RuntimeError):
            M.verify_target(None)
        self.assertEqual(self.commands, [])

    def test_existing_physical_usb_and_avd_verification_remain(self):
        with patch.multiple(M, BLUESTACKS=None, DEVICE="phone", SERIAL="USB123"), \
                patch.object(M, "run", side_effect=[b"phone", b"0"]):
            M.verify_target(None)
        with patch.multiple(M, BLUESTACKS=None, DEVICE=None, AVD="Research", SERIAL="emulator-5562"), \
                patch.object(M, "run", side_effect=[b"Research\nOK", b"1"]):
            M.verify_target(None)

    def test_original_ldplayer_index_zero_is_still_protected(self):
        listing = Mock(stdout=b"0,LDPlayer,1,2,1,3,4", returncode=0)
        with patch.multiple(M, BLUESTACKS=None, DEVICE=None, AVD=None), \
                patch.object(M.subprocess, "run", return_value=listing), self.assertRaisesRegex(RuntimeError, "index0 is protected"):
            M.verify_target(0)
        self.assertEqual(self.commands, [])

    def test_cli_cannot_use_loopback_as_a_physical_device(self):
        with patch.object(sys, "argv", ["observe.py", "--serial", "127.0.0.1:6610", "--device", "SM-S942B", "capture"]), \
                contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as caught:
            M.main()
        self.assertEqual(caught.exception.code, 2)
        self.assertEqual(self.commands, [])


if __name__ == "__main__":
    unittest.main()
