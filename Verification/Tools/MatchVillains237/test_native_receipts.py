"""Offline publication-read regression; no device or window calls."""
import json
import unittest
from unittest.mock import Mock

from native_receipts import read_receipt


class ReceiptReadTests(unittest.TestCase):
    def test_transient_sharing_violation_reads_the_actual_next_complete_receipt(self):
        reader=Mock(side_effect=[PermissionError("rename in progress"),'{"boot":"fresh","status":"error"}'])
        sleep=Mock()
        self.assertEqual(read_receipt("unused",read_text=reader,sleep=sleep),dict(boot="fresh",status="error"))
        self.assertEqual(reader.call_count,2)
        sleep.assert_called_once_with(.02)

    def test_permanent_permission_failure_is_bounded(self):
        reader=Mock(side_effect=PermissionError("held"))
        with self.assertRaises(PermissionError):read_receipt("unused",read_text=reader,sleep=lambda _:None)
        self.assertEqual(reader.call_count,3)

    def test_malformed_or_missing_receipt_is_never_retried_or_replaced(self):
        for failure in (FileNotFoundError("absent"),):
            reader=Mock(side_effect=failure)
            with self.assertRaises(type(failure)):read_receipt("unused",read_text=reader)
            self.assertEqual(reader.call_count,1)
        reader=Mock(return_value="truncated")
        with self.assertRaises(json.JSONDecodeError):read_receipt("unused",read_text=reader)
        self.assertEqual(reader.call_count,1)


if __name__ == "__main__":
    unittest.main()
