"""Byte-transparent recovery on closed recent QA packaging duplicates only."""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import stat
import subprocess


HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("base_storage", HERE.parent / "Level59/Level59Storage.py")
s = importlib.util.module_from_spec(spec)
spec.loader.exec_module(s)
OUTPUT = HERE / "StorageRecentBinaryInventory.json"
RECEIPT = HERE / "StorageRecentBinaryCompact.jsonl"
EXTENSIONS = {"", ".jar", ".dll"}
ROOTS = {build: s.BASE / build / "GeneratedGradle" for build in ("Build057D", "Build058A")}
TREES = ("launcher/build", "unityLibrary/build")
INDEXES = (
    "ReferenceParity/Android/Build057D/GeneratedGradleInputs.json",
    "Level058DeviceReview/Layout97Review/Android/Build058A/GeneratedGradleInputs.json",
)


def validate(path, root):
    if path.suffix.lower() not in EXTENSIONS or not any(path.is_relative_to(root / sub) for sub in TREES):
        raise ValueError(f"Outside the exact generated binary duplicate scope: {path}")
    if {"src", "sources", "Il2CppOutputProject"}.intersection(path.relative_to(root).parts):
        raise ValueError(f"Unexpected generated source in duplicate path: {path}")
    s.validate_ancestry(path)
    info = path.lstat()
    if not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
        raise ValueError(f"Not an ordinary single-link duplicate: {path}")
    return info


def inventory():
    s.no_active_cache_owners(ROOTS.values())
    files = {}
    excluded = []
    for build, root in ROOTS.items():
        for sub in TREES:
            tree = root / sub
            s.validate_ancestry(tree)
            for directory, dirs, names in os.walk(tree, followlinks=False):
                parent = Path(directory)
                dirs[:] = sorted(d for d in dirs if not ((parent/d).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT))
                for name in sorted(names):
                    path = parent / name
                    if path.suffix.lower() not in EXTENSIONS:
                        continue
                    info = path.lstat()
                    if info.st_size < 1024 ** 2 or info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                        continue
                    if info.st_nlink != 1 or info.st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                        excluded.append(str(path))
                        continue
                    validate(path, root)
                    files[path] = {"build": build, "path": str(path), "bytes": info.st_size, "allocated": s.allocation(path),
                                   "lastWriteNS": str(info.st_mtime_ns), "creationNS": str(info.st_birthtime_ns)}
    scope = s.ROOT / "Verification/Campaign/Chapter2Draft"
    checked = []
    for e in INDEXES:
        index = scope / e
        snapshot = json.loads(index.read_text(encoding="utf-8-sig"))
        root = Path(snapshot["project"])
        if any(root / row["path"] in files for row in snapshot["files"]):
            raise ValueError("A candidate is an exact frozen generated input")
        checked.append({"path":e,"sha256":s.content_sha(index)})
    info = {"status": "READ_ONLY_EXACT_RECENT_DUPLICATE_INVENTORY", "utc": s.utc(),
            "scope": "Closed generated launcher/unityLibrary build outputs only, extensionless/JAR/DLL >=1 MiB. No indexed inputs, sources, SO, APK or app files.",
            "checkedIndexes": checked, "excludedAliases": excluded,
            "files": [record for _, record in sorted(files.items())]}
    with OUTPUT.open("x", encoding="utf-8") as out:
        json.dump(info, out, indent=2)
        out.write("\n")
    print(json.dumps({"sha256":s.content_sha(OUTPUT),"files":len(files),
                      "logicalBytes":sum(r["bytes"] for r in files.values())}))


def same_stat(info, row):
    return info.st_size == row["bytes"] and str(info.st_mtime_ns) == row["lastWriteNS"] and \
        str(info.st_birthtime_ns) == row["creationNS"]


def compress(expected_sha):
    if s.content_sha(OUTPUT) != expected_sha:
        raise ValueError("The validated duplicate inventory changed")
    s.no_active_cache_owners(ROOTS.values())
    rows = json.loads(OUTPUT.read_bytes())["files"]
    command = str(Path(s.system_directory.value) / "compact.exe")
    total = 0
    with RECEIPT.open("x", encoding="utf-8") as out:
        for offset in range(0, len(rows), 12):
            batch = []
            for row in rows[offset:offset+12]:
                path = Path(row["path"])
                info = validate(path, ROOTS[row["build"]])
                if not same_stat(info, row) or info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                    raise ValueError(f"Duplicate candidate changed: {path}")
                batch.append((row, path, s.content_sha(path), s.allocation(path)))
            result = subprocess.run([command, "/C", "/I", "/Q", *(str(path) for _,path,_,_ in batch)],
                                    capture_output=True, text=True)
            if result.returncode:
                raise RuntimeError(f"compact failed: {result.stderr}")
            for row, path, before, bytes_before in batch:
                after = s.content_sha(path)
                info = validate(path, ROOTS[row["build"]])
                used = s.allocation(path)
                valid = after == before and same_stat(info, row) and bool(info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED)
                out.write(json.dumps({**row, "shaBefore":before,"shaAfter":after,"allocatedBefore":bytes_before,
                                     "allocatedAfter":used,"bytesAndDatesPreserved":valid})+"\n")
                out.flush()
                if not valid:
                    raise ValueError(f"Transparent byte/date check failed: {path}")
                total += bytes_before - used
            print(f"{min(offset+12,len(rows))}/{len(rows)} verified, {total} physical bytes saved", flush=True)
    print(json.dumps({"status":"PASS_EXACT_TRANSPARENT_COMPRESSION","files":len(rows),"savedBytes":total,
                      "receiptSHA256":s.content_sha(RECEIPT)}))


def main():
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="mode", required=True)
    sub.add_parser("inventory")
    sub.add_parser("compact").add_argument("--inventory-sha256", required=True)
    args=p.parse_args()
    inventory() if args.mode=="inventory" else compress(args.inventory_sha256)


if __name__ == "__main__":
    main()
