"""Validate an optional original observer screenshot for an action's before record.

This never authorizes an input. Live target, focus, recorder and after-capture
checks remain in observe.py. An expired valid source falls back to a new capture.
"""
from pathlib import Path
import hashlib
import json
import time


def reviewed_before(out, target, server_port, path, digest, *, now=None):
    out, path = Path(out).resolve(), Path(path).resolve()
    if not path.is_relative_to(out / "Screens") or not path.is_file():
        raise RuntimeError("Before snapshot is outside the exact native epoch")
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise RuntimeError("Before snapshot SHA differs")
    relative = str(path.relative_to(out))
    bound = False
    for line in reversed((out / "Actions.jsonl").read_text(encoding="utf-8").splitlines()):
        try:
            row = json.loads(line)
        except ValueError:
            continue
        if row.get("phase") == "capture" and row.get("file") == relative:
            bound = (row.get("sha256") == digest
                     and row.get("bluestacks_target") == target
                     and row.get("adb_server_port") == server_port)
            break
    if not bound:
        raise RuntimeError("Before snapshot has no matching original capture receipt")
    age = (time.time() if now is None else now) - path.stat().st_mtime
    if age < -.1:
        raise RuntimeError("Before snapshot clock differs")
    if age > 5:
        return None
    return dict(file=str(path), sha256=digest, age_seconds=age,
                qualification="Original exact-epoch capture at most five seconds old; before record only. Live dispatch checks and after capture still required.")
