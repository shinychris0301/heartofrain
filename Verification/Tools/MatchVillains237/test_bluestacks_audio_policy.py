"""Synthetic policy tests only; no host/guest queries or audio activation."""
import copy
import datetime as dt
import unittest

from bluestacks_audio_policy import AudioBinding, validate_gate


class BlueStacksAudioPolicy(unittest.TestCase):
    def setUp(self):
        self.binding = AudioBinding("127.0.0.1:6610", 28396,
            r"C:\Program Files\BlueStacks_polar\HD-Player.exe", 134386822580197315,
            "dd089020-8abf-40bf-b4d5-b71fde84af1d", "20261109T080650_122784900", 23924, 14439)
        self.now = dt.datetime(2026, 11, 9, 8, 7, tzinfo=dt.timezone.utc)
        self.host = dict(image=self.binding.host_image, creation_filetime=self.binding.host_creation_filetime)
        self.hold = dict(state="RELEASED", target_serial=self.binding.serial, boot_id=self.binding.boot_id,
                         host_pid=self.binding.host_pid, guest_capture_allowed=True, guest_input_allowed=True)
        name = "MV237_20261109T080650_122784900_0001.mp4"
        self.state = dict(session=self.binding.video_session, host_pid=23924, native_pid=14439,
            status="recording", native_ready=True, allow_store_capture=False, segments=[],
            bluestacks_target=self.binding.target().record(), health_utc="2026-11-09T08:06:59.9Z",
            segment_launch_utc="2026-11-09T08:06:50Z",
            pending=dict(remote="/sdcard/Download/"+name, file="Video/"+name))

    def check(self, **kwargs):
        return validate_gate(self.binding, self.state, self.hold, self.host, [28396], self.now, **kwargs)

    def test_matching_metadata_is_only_a_lease(self):
        self.assertAlmostEqual(self.check()["health_age_seconds"], .1)
        self.assertIn("no direct guest", self.check()["scope"])

    def test_privacy_and_access_holds_fail_closed(self):
        for key, value in [("state", "PRIVATE_AUTHENTICATION_PENDING"), ("guest_capture_allowed", False),
                           ("guest_input_allowed", False), ("host_pid", 1), ("boot_id", "other"),
                           ("target_serial", "phone")]:
            with self.subTest(key=key):
                original = copy.deepcopy(self.hold); self.hold[key] = value
                with self.assertRaises(ValueError): self.check()
                self.hold = original

    def test_host_epoch_image_and_listener_change_rejected(self):
        for host, owners in [(dict(self.host, creation_filetime=1), [28396]),
                             (dict(self.host, image=r"C:\other.exe"), [28396]),
                             (self.host, []), (self.host, [28396, 1]), (self.host, [1])]:
            with self.subTest(host=host, owners=owners), self.assertRaises(ValueError):
                validate_gate(self.binding, self.state, self.hold, host, owners, self.now)

    def test_source_replacement_stop_error_and_store_cannot_continue_audio(self):
        for key, value in [("status", "stopped"), ("status", "error"), ("session", "other"),
                           ("native_ready", False), ("native_pid", 1), ("host_pid", 1),
                           ("allow_store_capture", True), ("pending", None)]:
            with self.subTest(key=key):
                original = copy.deepcopy(self.state); self.state[key] = value
                with self.assertRaises(ValueError): self.check()
                self.state = original

    def test_boot_mismatch_and_pending_file_replacement_rejected(self):
        self.state["bluestacks_target"]["boot_id"] = "other"
        with self.assertRaises(ValueError): self.check()
        self.state["bluestacks_target"] = self.binding.target().record()
        self.state["pending"]["remote"] = "/sdcard/other.mp4"
        with self.assertRaises(ValueError): self.check()

    def test_stale_future_and_invalid_health_rejected(self):
        for value in ["2026-11-09T08:06:56Z", "2026-11-09T08:07:01Z", "not-a-time", "2026-11-09T08:07:00"]:
            with self.subTest(value=value):
                self.state["health_utc"] = value
                with self.assertRaises(ValueError): self.check()

    def test_headroom_prevents_start_past_video_cap(self):
        self.state["segment_launch_utc"] = "2026-11-09T08:04:20Z"  # ten seconds remain.
        with self.assertRaises(ValueError): self.check(required_headroom=15)
        self.assertEqual(self.check()["native_cap_headroom_seconds"], 10)

    def test_nonloopback_physical_and_wrong_image_configuration_rejected(self):
        values = vars(self.binding)
        for change in [dict(serial="phone"), dict(serial="192.168.1.1:6610"),
                       dict(host_image=r"C:\crosvm.exe"), dict(video_session="other")]:
            with self.subTest(change=change), self.assertRaises(ValueError): AudioBinding(**(values | change))


if __name__ == "__main__":
    unittest.main()
