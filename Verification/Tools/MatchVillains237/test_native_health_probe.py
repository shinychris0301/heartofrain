"""Offline probe retry tests; no device, window or gameplay calls."""
import subprocess
import unittest
from unittest.mock import Mock

from native_health_probe import retry_read_only_probe


class HealthProbeTests(unittest.TestCase):
    def test_transient_timeout_suspends_before_complete_fresh_probe(self):
        state = {"native_ready": True, "health_utc": "last_verified"}
        def probe():
            if state["native_ready"]:
                raise RuntimeError("Command 'get-state' timed out after 3 seconds")
            self.assertEqual(state["health_utc"], "last_verified")
            return [123]
        def suspend(_):
            state["native_ready"] = False
        self.assertEqual(retry_read_only_probe(probe, suspend), [123])
        self.assertFalse(state["native_ready"])

    def test_changed_target_or_focus_is_never_retried(self):
        for message in ("Bound guest boot changed", "Private store activity", "Owned recorder changed"):
            probe = Mock(side_effect=RuntimeError(message))
            suspend = Mock()
            with self.assertRaisesRegex(RuntimeError, message):
                retry_read_only_probe(probe, suspend)
            self.assertEqual(probe.call_count, 1)
            suspend.assert_not_called()

    def test_second_timeout_is_not_recovered(self):
        probe = Mock(side_effect=subprocess.TimeoutExpired(["get-state"], 3))
        suspend = Mock()
        with self.assertRaises(subprocess.TimeoutExpired):
            retry_read_only_probe(probe, suspend)
        self.assertEqual(probe.call_count, 2)
        suspend.assert_called_once()

    def test_target_change_after_timeout_propagates(self):
        probe = Mock(side_effect=[subprocess.TimeoutExpired(["get-state"], 3), RuntimeError("Boot changed")])
        with self.assertRaisesRegex(RuntimeError, "Boot changed"):
            retry_read_only_probe(probe, Mock())
        self.assertEqual(probe.call_count, 2)

    def test_success_does_not_suspend(self):
        suspend = Mock()
        self.assertEqual(retry_read_only_probe(lambda: [123], suspend), [123])
        suspend.assert_not_called()


if __name__ == "__main__":
    unittest.main()
