"""Extract the pinned Review297 VPS source package into a fresh private directory."""

import hashlib
import json
from pathlib import Path
import re
from zipfile import ZipFile


ARCHIVE = Path(r"C:\ProgramData\HeartOfTheRain\Review295Transport\Review297Inputs.zip")
DEST = Path(r"C:\ProgramData\HeartOfTheRain\Review297Inputs")
EXPECTED_SHA = "7760ff95dfbf7e1518403f6bf34ca5e4dccf64d1bce387943dc731acbb8dabbb"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def run():
    if not ARCHIVE.is_file() or digest(ARCHIVE.read_bytes()) != EXPECTED_SHA:
        raise RuntimeError("review297_archive_hash_mismatch")
    if not DEST.is_dir() or any(DEST.iterdir()):
        raise RuntimeError("review297_fresh_empty_destination_required")
    with ZipFile(ARCHIVE) as package:
        names = package.namelist()
        if len(names) != len(set(names)) or "InputManifest.json" not in names:
            raise RuntimeError("review297_archive_entries_invalid")
        manifest = json.loads(package.read("InputManifest.json"))
        if set(names) != set(manifest) | {"InputManifest.json"}:
            raise RuntimeError("review297_manifest_file_set_mismatch")
        for name in names:
            if not re.fullmatch(r"[A-Za-z0-9_./ -]+", name) or name.startswith("/") or "/../" in "/" + name:
                raise RuntimeError("review297_archive_path_invalid")
            if name != "InputManifest.json" and digest(package.read(name)) != manifest[name]:
                raise RuntimeError("review297_archive_member_hash_mismatch")
        for name in names:
            target = DEST / name
            target.parent.mkdir(parents=True, exist_ok=True)
            with target.open("xb") as output:
                output.write(package.read(name))
    for name, expected in manifest.items():
        if digest((DEST / name).read_bytes()) != expected:
            raise RuntimeError("review297_extracted_member_hash_mismatch")
    return {"status": "PASS_REVIEW297_STAGED_PACKAGE", "archiveSHA256": EXPECTED_SHA,
            "verifiedFiles": len(manifest), "newCatalogSHA256": manifest["Candidate/levels.json"],
            "newApprovalSHA256": manifest["Local_Approval.json"],
            "readinessSHA256": manifest["Backend/hotr_backend/readiness.py"]}


if __name__ == "__main__":
    print(json.dumps(run(), sort_keys=True))
