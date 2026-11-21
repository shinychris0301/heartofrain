"""Package only the verified replay candidate and Python source for a VPS copy test."""

import hashlib
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / ".verification-cache/Review297/Inputs.zip"
REPORT = ROOT / "Verification/Evidence/Review297/InputPackage.json"
CATALOG_SHA = "7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086"
APPROVAL_SHA = "a8730714538a98c2dd71a3707888c35b7f819bf02cb060e6825c13e84c5d9e05"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prepare():
    if ROOT.drive.upper() != "E:" or OUT.exists():
        raise ValueError("fresh E: output required")
    catalog = ROOT / "Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json"
    approval = ROOT / ".verification-cache/Review294/Local_Approval.json"
    qualification = ROOT / "Verification/Evidence/Review294/WorkerQualification.json"
    if digest(catalog) != CATALOG_SHA or digest(approval) != APPROVAL_SHA:
        raise ValueError("catalog or worker approval changed")
    if json.loads(qualification.read_text())["phoneLevel14Replay"]["outcome"] != "Won":
        raise ValueError("Level 14 qualification missing")
    bundle = ROOT / ".verification-cache/Review294/Worker"
    approved = json.loads(approval.read_text())
    worker_files = sorted(path for path in bundle.rglob("*") if path.is_file())
    if {path.relative_to(bundle).as_posix() for path in worker_files} != set(approved["files"]):
        raise ValueError("worker file set changed")
    for path in worker_files:
        if digest(path) != approved["files"][path.relative_to(bundle).as_posix()]:
            raise ValueError("worker bundle changed")
    backend = sorted((ROOT / "Backend/hotr_backend").glob("*.py"))
    if not backend or not (ROOT / "Backend/hotr_backend/__init__.py") in backend:
        raise ValueError("backend Python package missing")
    sources = {"Candidate/levels.json": catalog, "Local_Approval.json": approval,
               "hosted_rehearsal.py": ROOT / "Verification/Tools/Review295/hosted_rehearsal.py"}
    sources.update({"Backend/hotr_backend/" + path.name: path for path in backend})
    sources.update({"Worker/" + path.relative_to(bundle).as_posix(): path for path in worker_files})
    manifest = {name: digest(path) for name, path in sorted(sources.items())}
    OUT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(OUT, "w", ZIP_DEFLATED, compresslevel=6) as archive:
        for name, path in sorted(sources.items()):
            archive.write(path, name)
        archive.writestr("InputManifest.json", json.dumps(manifest, sort_keys=True) + "\n")
    result = {"status": "PASS_REVIEW297_INPUT_PACKAGE", "archiveSHA256": digest(OUT),
              "catalogSHA256": CATALOG_SHA, "approvalSHA256": APPROVAL_SHA,
              "workerFiles": len(worker_files), "backendPythonFiles": len(backend),
              "productionEnabled": False}
    REPORT.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    return result


if __name__ == "__main__":
    print(json.dumps(prepare()))

