"""Bounded read retry for transient Windows publication sharing violations.

No state adoption, validation bypass, writer retry or recording error recovery.
Callers still validate the complete newly read receipt in the usual way.
"""
import json
import time
from pathlib import Path


def read_receipt(path, *, read_text=None, sleep=time.sleep):
    path = Path(path)
    read_text = read_text or (lambda: path.read_text(encoding="utf-8"))
    for attempt in range(3):
        try:
            return json.loads(read_text())
        except PermissionError:
            if attempt == 2:
                raise
            sleep(.02)
