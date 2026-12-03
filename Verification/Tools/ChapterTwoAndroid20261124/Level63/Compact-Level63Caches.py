"""Compact approved closed Android build caches with a byte and date audit."""
import argparse
from collections import Counter
import importlib.util
import json
import os
from pathlib import Path
import shutil
import stat
import subprocess


HERE = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location("storage_checks", HERE.parent / "Level59/Level59Storage.py")
storage = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(storage)
REVIEW = storage.ROOT / "Verification/Campaign/Chapter2Draft/Level063DeviceReview"
OLD_BUILDS = ("Build056A", "Build056B", "Build056C", "Build056D", "Build056E", "Build057A", "Build057D", "Build058A")
DERIVED = ("unityLibrary/build/intermediates", "unityLibrary/build/il2cpp_arm64-v8a_Release",
           "launcher/build/intermediates")
CURRENT = {"isolatedPlayerDataCache": storage.BASE / "Game/Library/PlayerDataCache"}
CPP_OUTPUT = {
    "isolatedBeeIl2cppSources": storage.BASE / "Game/Library/Bee/artifacts/Android/il2cppOutput",
    "isolatedBeeIl2cppBackupSources": storage.BASE / "Game/Library/Bee/Android/Prj/IL2CPP/Il2CppBackup/il2cppOutput",
}
PACKAGE_CACHE = {"isolatedPackageCacheBinaries": storage.BASE / "Game/Library/PackageCache"}
CANONICAL = {"canonicalUnityArtifacts": storage.ROOT / "Unity/Library/Artifacts"}
OUTPUTS = {f"{build}:{subtree}": storage.BASE / build / "GeneratedGradle" / subtree
           for build in OLD_BUILDS for subtree in DERIVED}
ROOTS = {**CURRENT, **OUTPUTS, **CPP_OUTPUT, **PACKAGE_CACHE, **CANONICAL}
MINIMUM = 256 * 1024
TARGET_FREE = 2_350_000_000


def metadata(info):
    return {"bytes": info.st_size, "lastWriteNS": info.st_mtime_ns, "creationNS": info.st_birthtime_ns}


def candidates(roots, include_cpp):
    rows = []
    for scope, root in roots.items():
        if scope in CPP_OUTPUT and not include_cpp:
            continue
        if not root.exists():
            continue
        storage.validate_ancestry(root)
        for folder, dirs, files in os.walk(root, followlinks=False):
            parent = Path(folder)
            dirs[:] = [name for name in dirs if not (parent / name).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT]
            for name in files:
                path = parent / name
                if scope in CPP_OUTPUT and path.suffix.lower() not in {".c", ".cpp"}:
                    continue
                if scope in PACKAGE_CACHE and path.suffix.lower() not in {".dll", ".exe", ".so"}:
                    continue
                info = path.lstat()
                if (info.st_size < MINIMUM or info.st_nlink != 1 or not stat.S_ISREG(info.st_mode)
                    or info.st_file_attributes & (stat.FILE_ATTRIBUTE_REPARSE_POINT | stat.FILE_ATTRIBUTE_COMPRESSED)
                    or path.suffix.lower() in {".apk", ".aab", ".keystore", ".jks"}):
                    continue
                rows.append({"scope": scope, "path": str(path), **metadata(info), "allocation": storage.allocation(path)})
    frozen_reviews = (storage.ROOT / "Verification/Campaign/Chapter2Draft").glob("**/GeneratedGradleInputs.json")
    for manifest in frozen_reviews:
        document = json.loads(manifest.read_text(encoding="utf-8-sig"))
        project = Path(document["project"])
        for item in document["files"]:
            path = project / item["path"]
            if any(path.is_relative_to(root) for root in roots.values()):
                raise ValueError(f"A derived candidate is a frozen generated input: {path}")
    incompressible = {".jar", ".zip", ".png", ".jpg", ".webp", ".aac", ".ogg", ".mp4"}
    return sorted(rows, key=lambda row: (Path(row["path"]).suffix.lower() in incompressible,
                                         -row["allocation"], row["path"]))


def verify_no_owners():
    storage.no_active_cache_owners([storage.BASE / "Game", *(storage.BASE / name / "GeneratedGradle" for name in OLD_BUILDS)])


def validate(row):
    path = Path(row["path"])
    storage.validate_ancestry(path)
    info = path.lstat()
    if (not path.is_relative_to(ROOTS[row["scope"]]) or info.st_nlink != 1 or not stat.S_ISREG(info.st_mode)
        or metadata(info) != {key: row[key] for key in ("bytes", "lastWriteNS", "creationNS")}):
        raise ValueError(f"File scope, bytes or dates changed: {path}")
    return path, info


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--compact", action="store_true")
    scopes = parser.add_mutually_exclusive_group()
    scopes.add_argument("--before-install", action="store_true")
    scopes.add_argument("--isolated-package-cache", action="store_true")
    scopes.add_argument("--canonical-artifacts", action="store_true")
    args = parser.parse_args()
    verify_no_owners()
    if args.canonical_artifacts:
        unity = subprocess.run(["powershell.exe", "-NoProfile", "-Command", "(Get-Process Unity -ErrorAction SilentlyContinue).Count"],
                               capture_output=True, text=True, check=True)
        if unity.stdout.strip() != "0":
            raise RuntimeError("Unity Editor still owns the canonical cache.")
        roots = CANONICAL
    else:
        roots = PACKAGE_CACHE if args.isolated_package_cache else {**CURRENT, **OUTPUTS, **CPP_OUTPUT}
    rows = candidates(roots, args.before_install)
    free = shutil.disk_usage("E:/").free
    logical = Counter()
    for row in rows:
        logical[row["scope"]] += row["allocation"]
    print(json.dumps({"candidateFiles": len(rows), "allocationByScope": dict(logical), "freeBefore": free}), flush=True)
    if not args.compact:
        return

    executable = str(Path(storage.system_directory.value) / "compact.exe")
    if args.canonical_artifacts:
        receipt = REVIEW / "ClosedCanonicalArtifactsBeforeBuild063BInstall.jsonl"
        free_target = 805_306_368
    elif args.isolated_package_cache:
        receipt = REVIEW / "ClosedPackageBinariesBeforeBuild063BInstall.jsonl"
        free_target = 805_306_368
    else:
        receipt = REVIEW / ("ClosedStorageBeforeInstall.jsonl" if args.before_install else "ClosedStorageCompression.jsonl")
        free_target = 920_000_000 if args.before_install else TARGET_FREE
    saved, count = 0, 0
    with receipt.open("x", encoding="utf-8") as journal:
        for first in range(0, len(rows), 12):
            if shutil.disk_usage("E:/").free >= free_target:
                break
            batch = []
            for row in rows[first:first + 12]:
                path, info = validate(row)
                if info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                    raise ValueError(f"File compression changed after inventory: {path}")
                batch.append((path, row, storage.content_sha(path)))
            subprocess.run([executable, "/C", "/I", "/Q", *(str(path) for path, _, _ in batch)],
                           capture_output=True, text=True, check=True)
            for path, row, before in batch:
                after = storage.content_sha(path)
                _, info = validate(row)
                after_allocation = storage.allocation(path)
                same_bytes = before == after
                journal.write(json.dumps({**row, "sha256Before": before, "sha256After": after,
                                          "allocationAfter": after_allocation, "creationAndLastWriteUnchanged": True}) + "\n")
                journal.flush()
                if not same_bytes or not info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                    raise ValueError(f"NTFS compression byte verification failed: {path}")
                saved += row["allocation"] - after_allocation
                count += 1
            if first == 0 or first % 240 == 0:
                print(f"Verified compressed files {count}, saved bytes {saved}, available bytes {shutil.disk_usage('E:/').free}", flush=True)
    print(json.dumps({"status": "PASS_CACHE_BYTES_AND_DATES_PRESERVED", "files": count, "savedBytes": saved,
                      "freeAfter": shutil.disk_usage("E:/").free, "receiptSHA256": storage.content_sha(receipt)}), flush=True)


if __name__ == "__main__":
    main()
