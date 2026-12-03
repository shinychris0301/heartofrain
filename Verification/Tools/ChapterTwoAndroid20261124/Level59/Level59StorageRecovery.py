"""Recover verified space using only byte-transparent compression of closed binary leaves."""
import argparse
from collections import Counter
import importlib.util
import json
import os
from pathlib import Path
import stat
import subprocess


HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("storage_base", HERE / "Level59Storage.py")
s = importlib.util.module_from_spec(spec)
spec.loader.exec_module(s)
INVENTORY = HERE / "StorageRecoveryInventory.json"
OUTS = {"launcher/build", "unityLibrary/build"}
SOURCE = "unityLibrary/src/main/Il2CppOutputProject/Source"
OBJECTS = "unityLibrary/build/il2cpp_arm64-v8a_Release/il2cpp_cache"
BINARY_TYPES = {".a", ".dex", ".dll", ".resource", ".dat", ".jar"}


def allowed(path, generated, tier):
    if not path.is_absolute():
        return False
    if tier == "objects":
        return path.is_relative_to(generated / OBJECTS) and path.name.endswith((".o", ".o.d"))
    if tier == "generated":
        return path.is_relative_to(generated / SOURCE) and path.suffix in {".cpp", ".h"}
    return any(path.is_relative_to(generated / name) for name in OUTS) and (
        path.suffix in BINARY_TYPES or (not path.suffix and "intermediates" in path.parts)
    )


def validate(path, build, tier):
    permitted = s.OPTIONAL if tier == "objects" else s.OLD
    if build not in permitted or not allowed(path, s.BASE / build / "GeneratedGradle", tier):
        raise ValueError(f"Outside exact closed old-build scope: {path}")
    s.validate_ancestry(path)
    info = path.lstat()
    if not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
        raise ValueError(f"Not a single-link regular file: {path}")
    return info


def inventory():
    if INVENTORY.exists():
        raise FileExistsError(INVENTORY)
    roots = {name: s.BASE / name / "GeneratedGradle" for name in s.OLD + s.OPTIONAL}
    s.no_active_cache_owners(roots.values())
    files = {}
    large = Counter()
    count = Counter()
    for build, generated in roots.items():
        trees = {"objects": (OBJECTS,)} if build in s.OPTIONAL else {"generated": (SOURCE,), "duplicates": sorted(OUTS)}
        for tier, subpaths in trees.items():
            minimum = {"objects": 1, "generated": 64*1024, "duplicates": 1024*1024}[tier]
            for sub in subpaths:
                tree = generated / sub
                if not tree.exists():
                    continue
                s.validate_ancestry(tree)
                for directory, children, leaves in os.walk(tree, followlinks=False):
                    parent = Path(directory)
                    children[:] = sorted(n for n in children if not
                        ((parent / n).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT))
                    for leaf in sorted(leaves):
                        path = parent / leaf
                        if not allowed(path, generated, tier):
                            continue
                        status = path.lstat()
                        if status.st_size < minimum or status.st_nlink != 1 or status.st_file_attributes & (
                            stat.FILE_ATTRIBUTE_REPARSE_POINT | stat.FILE_ATTRIBUTE_COMPRESSED
                        ):
                            continue
                        info = validate(path, build, tier)
                        record = {"build": build, "tier": tier, "path": str(path),
                                  "bytes": info.st_size, "allocatedBytes": s.allocation(path),
                                  "lastWriteNS": str(info.st_mtime_ns), "creationNS": str(info.st_birthtime_ns)}
                        files[path] = record
                        large[tier] += info.st_size
                        count[tier] += 1

    scope = s.ROOT / "Verification/Campaign/Chapter2Draft"
    for index in sorted(scope.glob("**/GeneratedGradleInputs.json")):
        doc = json.loads(index.read_text(encoding="utf-8-sig"))
        base = Path(doc["project"])
        for row in doc["files"]:
            target = base / row["path"]
            if target not in files:
                continue
            if files[target]["tier"] != "generated" or files[target]["bytes"] != row["bytes"]:
                raise ValueError(f"Unexpected indexed source candidate: {target}")
            if "inputSHA256" in files[target] and files[target]["inputSHA256"] != row["sha256"]:
                raise ValueError(f"Frozen input indexes disagree: {target}")
            files[target]["inputSHA256"] = row["sha256"]
    for row in files.values():
        if row["tier"] == "generated" and "inputSHA256" not in row:
            raise ValueError(f"Generated source does not have a matching frozen input hash: {row['path']}")
    report = {"status": "READ_ONLY_LEVEL59_NATIVE_STORAGE_RECOVERY_LEAVES", "utc": s.utc(),
              "scope": "Non-reparse single-link old exported compiler objects, duplicate binary build outputs, and separately tracked frozen generated code. No app or APK paths.",
              "counts": dict(count), "logicalBytes": dict(large), "files": [row for _, row in sorted(files.items())]}
    INVENTORY.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"sha256": s.content_sha(INVENTORY), "counts": dict(count), "logicalBytes": dict(large)}))


def run(args):
    if s.content_sha(INVENTORY) != args.inventory_sha256:
        raise ValueError("Reviewed inventory changed")
    rows = [r for r in json.loads(INVENTORY.read_bytes())["files"] if r["tier"] == args.tier]
    s.no_active_cache_owners({s.BASE / row["build"] / "GeneratedGradle" for row in rows})
    receipt_path = HERE / f"StorageRecoveryCompact_{args.tier}.jsonl"
    compact = str(Path(s.system_directory.value) / "compact.exe")
    saved = 0
    with receipt_path.open("x", encoding="utf-8") as receipt:
        for offset in range(0, len(rows), 12):
            batch = []
            for row in rows[offset:offset + 12]:
                path = Path(row["path"])
                info = validate(path, row["build"], args.tier)
                if info.st_size != row["bytes"] or str(info.st_mtime_ns) != row["lastWriteNS"] or \
                   str(info.st_birthtime_ns) != row["creationNS"] or info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                    raise ValueError(f"Candidate size/dates/attribute changed: {path}")
                before = s.content_sha(path)
                if row.get("inputSHA256", before) != before:
                    raise ValueError(f"Frozen generated input differs before compression: {path}")
                batch.append((row, path, before, s.allocation(path)))

            # Every arg is a verified exact leaf. No recursion, deletion or renaming.
            result = subprocess.run([compact, "/C", "/I", "/Q", *(str(p) for _, p, _, _ in batch)],
                                    capture_output=True, text=True)
            if result.returncode:
                raise RuntimeError(f"compact.exe failed: {result.stderr}")
            for row, path, before, before_size in batch:
                after = s.content_sha(path)
                after_size = s.allocation(path)
                info = validate(path, row["build"], args.tier)
                unchanged = (before == after and info.st_size == row["bytes"] and
                             str(info.st_mtime_ns) == row["lastWriteNS"] and str(info.st_birthtime_ns) == row["creationNS"])
                receipt.write(json.dumps({**row, "shaBefore": before, "shaAfter": after,
                             "allocationBefore": before_size, "allocationAfter": after_size, "datesAndBytesUnchanged": unchanged}) + "\n")
                receipt.flush()
                if not unchanged or not info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                    raise ValueError(f"Compression failed its dates/bytes proof: {path}")
                saved += before_size - after_size
            print(f"{args.tier}: {min(offset+12,len(rows))}/{len(rows)} exact files, {saved} physical bytes saved", flush=True)
    print(json.dumps({"status": "PASS_EXACT_DATES_BYTES", "files": len(rows), "savedBytes": saved,
                      "sha256": s.content_sha(receipt_path)}))


def main():
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="cmd", required=True)
    sub.add_parser("inventory")
    action = sub.add_parser("compact")
    action.add_argument("--tier", required=True, choices=("objects", "duplicates", "generated"))
    action.add_argument("--inventory-sha256", required=True)
    args = parser.parse_args()
    inventory() if args.cmd == "inventory" else run(args)


if __name__ == "__main__":
    main()
