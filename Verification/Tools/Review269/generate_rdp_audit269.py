"""Emit a self-contained, read-only RDP command for the Level 269 history audit.

The command transports only the candidate catalog and audit source through the
RDP clipboard. It makes a SQLite online backup in a temporary server directory,
prints aggregate counts, and removes that temporary directory on exit.
"""

from __future__ import annotations

import base64
import gzip
import hashlib
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
CATALOG = ROOT / "Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json"
AUDIT = ROOT / "Backend/hotr_backend/campaign_history_audit247.py"
# The hosted catalog has a Level 17 moss hotfix (13 vs the local catalog's 12).
HOSTED_SHA = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"
NEW_SHA = "7470cc0ffece1691f08bff797294a94563012240737e7b6f81c9a727b9b79a0c"


def packed(path: Path) -> str:
    return base64.b64encode(gzip.compress(path.read_bytes(), mtime=0)).decode("ascii")


def main() -> None:
    if hashlib.sha256(CATALOG.read_bytes()).hexdigest() != NEW_SHA:
        raise SystemExit("candidate catalog changed since preflight")
    script = f'''import base64, gzip, hashlib, json, pathlib, sqlite3, sys, tempfile, types
from contextlib import closing
root = pathlib.Path(r"C:\\Apps\\HeartOfTheRain\\Monetization126\\Backend")
sys.path.insert(0, str(root))
import hotr_backend
name = "hotr_backend.campaign_history_audit247"
module = types.ModuleType(name)
module.__package__ = "hotr_backend"
sys.modules[name] = module
source = gzip.decompress(base64.b64decode("{packed(AUDIT)}")).decode("utf-8")
exec(compile(source, "<Review269History>", "exec"), module.__dict__)
active = root / "config" / "levels.json"
assert hashlib.sha256(active.read_bytes()).hexdigest() == "{HOSTED_SHA}", "hosted catalog differs"
manifest = json.loads(pathlib.Path(r"C:\\ProgramData\\HeartOfTheRain\\services\\staging-manifest.json").read_text(encoding="utf-8-sig"))
database = pathlib.Path(manifest["dataDirectory"]) / "authority.sqlite3"
assert database.is_file(), "authority database missing"
with tempfile.TemporaryDirectory(prefix="Review269-", dir=r"C:\\ProgramData\\HeartOfTheRain") as folder:
    folder = pathlib.Path(folder)
    candidate = folder / "candidate.json"
    candidate.write_bytes(gzip.decompress(base64.b64decode("{packed(CATALOG)}")))
    assert hashlib.sha256(candidate.read_bytes()).hexdigest() == "{NEW_SHA}", "candidate catalog differs"
    snapshot = folder / "authority.sqlite3"
    with closing(sqlite3.connect("file:" + database.as_posix() + "?mode=ro", uri=True)) as live, closing(sqlite3.connect(snapshot)) as copy:
        live.backup(copy)
    try:
        result = module.audit(snapshot, active, candidate)
    except module.HistoryAuditError as error:
        with closing(sqlite3.connect(snapshot)) as db:
            from hotr_backend.operations import _objects, _expected
            from hotr_backend.sdk_schema125 import expected_sdk_objects
            from hotr_backend.staging_empty_versioned_upgrade117 import _expected16
            schema = db.execute("SELECT version FROM schema_info").fetchall()
            version = schema[0][0] if len(schema) == 1 else None
            actual = _objects(db)
            expected = (expected_sdk_objects() if version == 125 else
                        _expected16() if version == 16 else _expected(version) if version == 15 else ())
            actual_by_name = {{(r[0], r[1]): r[3] for r in actual}}
            expected_by_name = {{(r[0], r[1]): r[3] for r in expected}}
            diagnostics = {{"status": "audit_diagnostic", "reason": str(error),
                "causeType": type(error.__cause__).__name__ if error.__cause__ else None,
                "schemaVersion": version, "quickCheck": db.execute("PRAGMA quick_check").fetchall(),
                "foreignKeyViolations": len(db.execute("PRAGMA foreign_key_check").fetchall()),
                "unexpectedObjects": sorted(str(k) for k in actual_by_name.keys() - expected_by_name.keys()),
                "missingObjects": sorted(str(k) for k in expected_by_name.keys() - actual_by_name.keys()),
                "changedObjectDefinitions": sorted(str(k) for k in actual_by_name.keys() & expected_by_name.keys()
                                                    if actual_by_name[k] != expected_by_name[k])}}
        print(json.dumps(diagnostics, indent=2))
    else:
        keys = ("status", "schemaVersion", "attemptsTotal", "attemptsByState", "attemptsByCatalog",
                "activeAttemptsByCatalog", "replayAttempts", "replayLevelMismatches",
                "pendingReplayOperations", "workerSlotOccupied", "boundAttempts",
                "unboundAttempts", "bindingFieldMismatches", "blockers", "catalogActivated", "migrationReady")
        print(json.dumps({{key: result[key] for key in keys}}, indent=2))
'''
    payload = base64.b64encode(gzip.compress(script.encode("utf-8"), mtime=0)).decode("ascii")
    command = (
        "& 'C:\\Apps\\HeartOfTheRain\\Backend\\.venv-service\\Scripts\\python.exe' -B -c "
        + '"import base64,gzip;exec(gzip.decompress(base64.b64decode(\''
        + payload
        + "\')).decode())\""
    )
    output = Path(r"E:\HOTR_BuildTemp\Review269\RdpAuditCommand.txt")
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(command, encoding="ascii")
    print(f"{output} ({len(command)} characters)")


if __name__ == "__main__":
    main()
