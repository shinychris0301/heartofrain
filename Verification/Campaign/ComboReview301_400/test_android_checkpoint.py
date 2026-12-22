import ctypes
import importlib.util
import json
import os
import tempfile
import time
import unittest
from ctypes import wintypes
from pathlib import Path
from threading import Timer

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("play_ldplayer", HERE.parent/"Chapter4/PlayerReview/play_ldplayer.py")
driver = importlib.util.module_from_spec(spec)
spec.loader.exec_module(driver)


@unittest.skipUnless(os.name == "nt", "Windows receipt sharing")
class AndroidReceiptTest(unittest.TestCase):
    def test_locked_previous_receipt_is_replaced_after_reader_closes(self):
        windows = ctypes.WinDLL("kernel32", use_last_error=True)
        open_file = windows.CreateFileW
        open_file.argtypes = [wintypes.LPCWSTR, wintypes.DWORD, wintypes.DWORD, wintypes.LPVOID,
                              wintypes.DWORD, wintypes.DWORD, wintypes.HANDLE]
        open_file.restype = wintypes.HANDLE
        close = windows.CloseHandle
        close.argtypes = [wintypes.HANDLE]
        close.restype = wintypes.BOOL
        scratch = ROOT/".verification-cache"
        scratch.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=scratch) as directory:
            path = Path(directory)/"Pending.json"
            original = {"turn": 5, "attempt": "same"}
            next_turn = {"turn": 6, "attempt": "same"}
            driver.stash(path, original)
            # FILE_SHARE_READ permits observation and disallows replacement until the reader closes.
            handle = open_file(str(path), 0x80000000, 1, None, 3, 0, None)
            self.assertNotEqual(handle, wintypes.HANDLE(-1).value)
            release = Timer(.35, close, args=(handle,))
            release.start()
            started = time.monotonic()
            try:
                probe = path.with_suffix(".locked")
                probe.write_text("reader lock probe", encoding="utf-8")
                with self.assertRaises(PermissionError):
                    probe.replace(path)
                self.assertEqual(json.loads(path.read_bytes()), original)
                driver.stash(path, next_turn)
                elapsed = time.monotonic()-started
            finally:
                release.join()
            self.assertGreaterEqual(elapsed, .30)
            self.assertEqual(json.loads(path.read_bytes()), next_turn)
            self.assertFalse(path.with_suffix(".pending").exists())


if __name__ == "__main__":
    unittest.main()
