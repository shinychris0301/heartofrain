"""Archive the exact approved hosted replay bundle without changing service state.

The script runs on the VPS. It verifies the current approval, pins and catalog,
copies the bundle into a fresh private directory, and verifies every archived
file before publishing the directory. It never reads or copies the authority
database, credentials or payment material.
"""

from __future__ import annotations

import hashlib
import json
import os
from pathlib import Path
import shutil
import sys


APPROVAL = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"
PINS = "f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f"
CATALOG = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"
LEVEL17 = "9b196ae5a76366a1f9c9ba1ac2b6c7ec882ad690524471f2c07ea057f0b8323a"


def sha(path: Path) -> str:
    value = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def archive(manifest_path: Path, backend_root: Path, destination: Path) -> dict:
    sys.path.insert(0, str(backend_root))
    from hotr_backend.replay_contract import ApprovedWorker

    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    replay = manifest["replay"]
    if replay["enabled"] is not True or replay["approvalSHA256"] != APPROVAL:
        raise RuntimeError("hosted_worker_approval_changed")
    source_root = Path(replay["bundle"]).resolve(strict=True)
    source_approval = Path(replay["approvalFile"]).resolve(strict=True)
    catalog = (backend_root / "config" / "levels.json").resolve(strict=True)
    jobs = (Path(manifest["dataDirectory"]) / "replay-jobs").resolve(strict=True)
    _, pins, pins_sha = ApprovedWorker(source_root, source_approval, APPROVAL, jobs,
                                       enabled=True)._verify_bundle()
    if pins_sha != PINS or pins["levels"][16]["sha256"] != LEVEL17 or sha(catalog) != CATALOG:
        raise RuntimeError("hosted_worker_or_catalog_changed")
    levels = json.loads(catalog.read_text(encoding="utf-8-sig"))["levels"]
    if len(levels) != 50 or any(level["level"] != pin["level"]
                                or level["configHash"] != pin["sha256"]
                                or level["moves"] != pin["moves"]
                                for level, pin in zip(levels, pins["levels"], strict=True)):
        raise RuntimeError("hosted_catalog_worker_mismatch")

    destination = destination.absolute()
    parent = destination.parent.resolve(strict=True)
    if destination.parent != parent or destination.is_relative_to(source_root) or source_root.is_relative_to(destination):
        raise RuntimeError("archive_path_invalid")
    pending = parent / (destination.name + ".pending")
    if destination.exists() or pending.exists() or destination.is_symlink() or pending.is_symlink():
        raise RuntimeError("archive_destination_exists")
    worker_bytes = sum(path.stat().st_size for path in source_root.rglob("*") if path.is_file())
    if shutil.disk_usage(parent).free < worker_bytes + 100_000_000:
        raise RuntimeError("archive_disk_space_insufficient")

    pending.mkdir(mode=0o700)
    shutil.copytree(source_root, pending / "Worker", symlinks=False)
    shutil.copy2(source_approval, pending / "approval.json")
    shutil.copy2(catalog, pending / "levels.json")
    archived_approval = pending / "approval.json"
    if sha(archived_approval) != APPROVAL or sha(pending / "levels.json") != CATALOG:
        raise RuntimeError("archived_metadata_mismatch")
    _, archived_pins, archived_pins_sha = ApprovedWorker(pending / "Worker", archived_approval,
        APPROVAL, jobs, enabled=True)._verify_bundle()
    if archived_pins_sha != PINS or archived_pins["levels"][16]["sha256"] != LEVEL17:
        raise RuntimeError("archived_worker_mismatch")
    receipt = {"status": "verified_inactive_worker_archive", "approvalSHA256": APPROVAL,
               "pinsSHA256": PINS, "catalogSHA256": CATALOG, "level17SHA256": LEVEL17,
               "workerFiles": len(json.loads(archived_approval.read_text(encoding="utf-8"))["files"]),
               "workerBytes": worker_bytes, "serviceChanged": False, "databaseChanged": False}
    (pending / "receipt.json").write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
    os.replace(pending, destination)
    return receipt


if __name__ == "__main__":
    manifest_path, backend_root, destination = map(Path, sys.argv[1:4])
    print(json.dumps(archive(manifest_path, backend_root, destination), indent=2, sort_keys=True))
