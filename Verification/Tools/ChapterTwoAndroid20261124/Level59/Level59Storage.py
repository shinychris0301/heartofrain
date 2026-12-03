"""Inventory and optionally compact exact closed-build native binary leaves on NTFS."""
import argparse
import ctypes
import datetime
import hashlib
import json
import os
import stat
import subprocess
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
BASE = Path("E:/HOTR_BuildTemp/ChapterTwo20261123")
INVENTORY = Path(__file__).with_name("StorageInventory.json")
OLD = ("Build056A", "Build056B", "Build056C", "Build056D", "Build056E", "Build057A", "Build057C")
OPTIONAL = ("Build057D", "Build058A")
SUBTREES = ("launcher/build", "unityLibrary/build", "unityLibrary/.cxx")

allocated_low = ctypes.windll.kernel32.GetCompressedFileSizeW
allocated_low.argtypes = (ctypes.c_wchar_p, ctypes.POINTER(ctypes.c_uint32))
allocated_low.restype = ctypes.c_uint32
system_directory = ctypes.create_unicode_buffer(32767)
if not ctypes.windll.kernel32.GetSystemDirectoryW(system_directory, len(system_directory)):
    raise OSError("Cannot locate Windows System32")


def utc():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()


def content_sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def allocation(path):
    high = ctypes.c_uint32()
    low = allocated_low(str(path), ctypes.byref(high))
    if low == 0xffffffff:
        raise OSError(f"Cannot read allocation for {path}")
    return low + (high.value << 32)


def no_active_cache_owners(cache_roots):
    query = "Get-CimInstance Win32_Process | Select-Object Name,ProcessId,CommandLine | ConvertTo-Json -Compress"
    raw = subprocess.check_output(["powershell.exe", "-NoProfile", "-Command", query], encoding="utf-8")
    processes = json.loads(raw)
    owners = []
    for p in processes:
        line = (p["CommandLine"] or "").replace("/", "\\").lower()
        if any(str(cache).lower() in line for cache in cache_roots):
            owners.append({"name": p["Name"], "pid": p["ProcessId"]})
    if owners:
        raise RuntimeError(f"Candidate paths referenced by active processes: {owners}")


def validate_ancestry(path):
    for part in (path, *path.parents):
        if part.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            raise ValueError(f"Reparse point at {part}")
    if path.resolve() != path:
        raise ValueError(f"Resolved path changed: {path}")


def validate_leaf(path, build):
    expected = (BASE / build / "GeneratedGradle").resolve()
    if build not in OLD + OPTIONAL or path.suffix != ".so" or not any(
        path.is_relative_to(expected / sub) for sub in SUBTREES
    ):
        raise ValueError(f"Outside explicit native build output scope: {path}")
    validate_ancestry(path)
    info = path.lstat()
    if not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
        raise ValueError(f"Expected single-link regular file: {path}")
    return info


def capture():
    if INVENTORY.exists():
        raise FileExistsError(INVENTORY)
    workspaces = [BASE / build / "GeneratedGradle" for build in OLD + OPTIONAL]
    no_active_cache_owners(workspaces)
    candidates = {}
    excluded = []
    counts = {}
    for build in OLD + OPTIONAL:
        counts[build] = {"files": 0, "logicalBytes": 0, "allocatedBytes": 0}
        for sub in SUBTREES:
            tree = BASE / build / "GeneratedGradle" / sub
            if not tree.exists():
                continue
            validate_ancestry(tree)
            for directory, children, files in os.walk(tree, followlinks=False):
                parent = Path(directory)
                children[:] = sorted(d for d in children if not
                                     ((parent / d).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT))
                for name in sorted(files):
                    path = parent / name
                    if path.suffix != ".so":
                        continue
                    status = path.lstat()
                    if status.st_nlink != 1 or status.st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                        excluded.append(str(path))
                        continue
                    info = validate_leaf(path, build)
                    if info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                        continue
                    record = {"build": build, "tier": "older" if build in OLD else "optional",
                              "path": str(path), "bytes": info.st_size, "allocatedBytes": allocation(path)}
                    candidates[path] = record
                    counts[build]["files"] += 1
                    counts[build]["logicalBytes"] += record["bytes"]
                    counts[build]["allocatedBytes"] += record["allocatedBytes"]
    indexes = sorted((ROOT / "Verification/Campaign/Chapter2Draft").glob("**/GeneratedGradleInputs.json"))
    for index in indexes:
        doc = json.loads(index.read_text(encoding="utf-8-sig"))
        for row in doc["files"]:
            if Path(doc["project"]) / row["path"] in candidates:
                raise ValueError(f"A proposed binary is in generated input index {index}: {row['path']}")
    result = {"status": "READ_ONLY_NATIVE_BUILD_LEAF_INVENTORY", "utc": utc(),
              "scope": "Closed generated Gradle .so leaves only. Single-link, nonreparse. APKs and source/index inputs excluded.",
              "checkedGeneratedInputIndexes": [p.relative_to(ROOT).as_posix() for p in indexes],
              "activeCandidatePathReferences": [], "counts": counts,
              "excludedHardLinkedOrReparseFiles": excluded,
              "files": [row for path, row in sorted(candidates.items())]}
    INVENTORY.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"sha256": content_sha(INVENTORY), "counts": counts}))


def compact(args):
    if content_sha(INVENTORY) != args.inventory_sha256:
        raise ValueError("Reviewed storage inventory identity changed")
    inv = json.loads(INVENTORY.read_bytes())
    out = INVENTORY.with_name(f"StorageCompact_{args.tier}.jsonl")
    if out.exists():
        raise FileExistsError(out)
    rows = [row for row in inv["files"] if row["tier"] == args.tier]
    no_active_cache_owners({BASE / row["build"] / "GeneratedGradle" for row in rows})
    command = str(Path(system_directory.value) / "compact.exe")
    tally = Counter()
    with out.open("x", encoding="utf-8") as receipt:
        for row in rows:
            path = Path(row["path"])
            info = validate_leaf(path, row["build"])
            if info.st_size != row["bytes"] or info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                raise ValueError(f"Expected unchanged uncompressed file: {path}")
            before = content_sha(path)
            before_alloc = allocation(path)
            # An exact file argument only. No /S, path wildcard, move or delete.
            result = subprocess.run([command, "/C", "/I", "/Q", str(path)], capture_output=True, text=True)
            after = content_sha(path)
            after_alloc = allocation(path)
            new_status = validate_leaf(path, row["build"])
            record = {**row, "utc": utc(), "sha256Before": before, "sha256After": after,
                      "allocatedBefore": before_alloc, "allocatedAfter": after_alloc,
                      "compactExit": result.returncode}
            receipt.write(json.dumps(record) + "\n")
            receipt.flush()
            if result.returncode or before != after or new_status.st_size != row["bytes"] or not (
                new_status.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED
            ):
                raise RuntimeError(f"Transparent compression failed its byte proof for {path}: {result.stderr}")
            tally[row["build"]] += before_alloc - after_alloc
            if tally.total() // 100_000_000 != (tally.total() - before_alloc + after_alloc) // 100_000_000:
                print(f"Transparent bytes saved so far: {tally.total()}", flush=True)
    print(json.dumps({"status": "PASS_TRANSPARENT_COMPRESSION_BYTES_PRESERVED", "tier": args.tier,
                      "files": len(rows), "savedBytes": tally.total(), "savedByBuild": dict(tally),
                      "receiptSHA256": content_sha(out)}))


def main():
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="op", required=True)
    sub.add_parser("inventory")
    approved = sub.add_parser("compact")
    approved.add_argument("--tier", choices=("older", "optional"), required=True)
    approved.add_argument("--inventory-sha256", required=True)
    args = parser.parse_args()
    if args.op == "inventory":
        capture()
    else:
        compact(args)


if __name__ == "__main__":
    main()
