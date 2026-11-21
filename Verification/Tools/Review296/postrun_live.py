"""Read-only postrun guard for the live VPS staging authority."""

from contextlib import closing
import hashlib
import json
from pathlib import Path
import sqlite3
import subprocess
from urllib.request import urlopen


ROOT = Path(r"C:\ProgramData\HeartOfTheRain")
MANIFEST = ROOT / "services/staging-manifest.json"
CATALOG = Path(r"C:\Apps\HeartOfTheRain\Monetization126\Backend\config\levels.json")
EXPECTED_CATALOG = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"
EXPECTED_APPROVAL = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"


def main():
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8-sig"))
    with closing(sqlite3.connect((Path(manifest["dataDirectory"]) / "authority.sqlite3").as_uri()
                                 + "?mode=ro", uri=True)) as db:
        schema = db.execute("SELECT version FROM schema_info").fetchone()[0]
        attempts = db.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
    catalog_hash = hashlib.sha256(CATALOG.read_bytes()).hexdigest()
    approval = manifest["replay"]["approvalSHA256"]
    service = subprocess.run(["sc.exe", "query", "HOTRStaging"], capture_output=True,
                             text=True, timeout=10, check=True).stdout
    with urlopen("http://127.0.0.1:8751/readyz", timeout=8) as response:
        ready = json.load(response).get("status") == "ready"
    passed = (schema == 125 and catalog_hash == EXPECTED_CATALOG
              and approval == EXPECTED_APPROVAL and "RUNNING" in service and ready)
    print(json.dumps({"status": "PASS_LIVE_UNCHANGED" if passed else "FAIL_LIVE_GUARD",
                      "schema": schema, "attemptsAtCheck": attempts,
                      "catalogSHA256": catalog_hash, "approvalSHA256": approval,
                      "serviceRunning": "RUNNING" in service, "ready": ready,
                      "liveCatalogActivated": catalog_hash != EXPECTED_CATALOG}, sort_keys=True))
    if not passed:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
