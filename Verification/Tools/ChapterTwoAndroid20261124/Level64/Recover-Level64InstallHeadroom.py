"""Compact closed isolated build caches while checking every file's bytes and dates."""
import importlib.util
import json
import os
from pathlib import Path
import shutil
import stat
import subprocess


SUPPORT = Path(__file__).resolve().parents[1] / "Level59/Level59Storage.py"
spec = importlib.util.spec_from_file_location("closed_android_cache", SUPPORT)
storage = importlib.util.module_from_spec(spec)
spec.loader.exec_module(storage)
LIBRARY = storage.BASE / "Game/Library"
ROOTS = (LIBRARY / "Bee", LIBRARY / "BurstCache")
MINIMUM = 262144
MAXIMUM = 32 * 2**20
TARGET = int(.62 * 2**30)
EXCLUDED = {".apk", ".apks", ".aab", ".jar", ".aar", ".zip", ".gz", ".png", ".jpg", ".jpeg", ".webp", ".ogg",
            ".mp3", ".mp4", ".keystore", ".jks", ".cs", ".java", ".meta"}
LINK_OR_SPARSE = stat.FILE_ATTRIBUTE_REPARSE_POINT | stat.FILE_ATTRIBUTE_SPARSE_FILE


def metadata(info):
    return info.st_size, info.st_birthtime_ns, info.st_mtime_ns


def inventory():
    rows = []
    for root in ROOTS:
        storage.validate_ancestry(root)
        for folder, children, files in os.walk(root, followlinks=False):
            directory = Path(folder)
            children[:] = [name for name in children if not (directory / name).lstat().st_file_attributes & LINK_OR_SPARSE]
            for name in files:
                path = directory / name
                info = path.lstat()
                if (path.suffix.lower() in EXCLUDED or not MINIMUM <= info.st_size <= MAXIMUM or info.st_nlink != 1
                    or not stat.S_ISREG(info.st_mode)
                    or info.st_file_attributes & (LINK_OR_SPARSE | stat.FILE_ATTRIBUTE_COMPRESSED)):
                    continue
                rows.append((path, metadata(info), storage.allocation(path)))
    return sorted(rows, key=lambda row: (-row[2], str(row[0])))


def main():
    storage.no_active_cache_owners([storage.BASE / "Game"])
    if subprocess.check_output(["powershell.exe", "-NoProfile", "-Command",
                                "(Get-Process Unity -ErrorAction SilentlyContinue).Count"], text=True).strip() != "0":
        raise RuntimeError("Unity must be closed before cache compaction.")
    candidates = inventory()
    root = storage.ROOT / "Verification/Campaign/Chapter2Draft/Level064DeviceReview"
    destination = root / "ClosedIsolatedCachesBeforeInstall.jsonl"
    print(json.dumps({"candidateFiles": len(candidates), "allocatedBytes": sum(row[2] for row in candidates),
                      "freeBefore": shutil.disk_usage("E:/").free}), flush=True)
    executable = Path(storage.system_directory.value) / "compact.exe"
    total = written = 0
    with destination.open("x", encoding="utf-8") as journal:
        for first in range(0, len(candidates), 12):
            if shutil.disk_usage("E:/").free >= TARGET:
                break
            before = []
            for path, details, allocation in candidates[first:first + 12]:
                storage.validate_ancestry(path)
                info = path.lstat()
                if not any(path.is_relative_to(root) for root in ROOTS) or info.st_nlink != 1 or metadata(info) != details:
                    raise RuntimeError(f"Derived cache scope or epoch changed: {path}")
                before.append((path, details, allocation, storage.content_sha(path)))
            subprocess.run([str(executable), "/C", "/I", "/Q", *(str(row[0]) for row in before)],
                           capture_output=True, text=True, check=True)
            for path, details, old, digest in before:
                info = path.lstat()
                current = storage.allocation(path)
                confirmed = storage.content_sha(path)
                if (confirmed != digest or metadata(info) != details or info.st_nlink != 1
                    or not info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED):
                    raise RuntimeError(f"NTFS compaction did not preserve the derived payload: {path}")
                journal.write(json.dumps({"path": str(path), "bytes": details[0], "birthNs": details[1], "writeNs": details[2],
                    "beforeSHA256": digest, "afterSHA256": confirmed, "allocatedBefore": old, "allocatedAfter": current}) + "\n")
                journal.flush()
                written += 1
                total += old - current
            if first % 120 == 0:
                print(f"Verified {written} files, saved {total} bytes, E free {shutil.disk_usage('E:/').free}", flush=True)
    print(json.dumps({"status": "PASS_CLOSED_CACHE_COMPACTION", "files": written, "reclaimedBytes": total,
                      "freeAfter": shutil.disk_usage("E:/").free, "journalSHA256": storage.content_sha(destination)}), flush=True)


if __name__ == "__main__":
    main()
