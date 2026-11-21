"""Run the exact owned launcher as LocalService, then stop after loopback health.

The live mode is only valid while both public Caddy and API services are stopped.
"""

import json
from pathlib import Path
import re
import sqlite3
import subprocess
import sys
import threading
import time
import uuid
from urllib.request import urlopen
from urllib.error import HTTPError


ROOT = Path(r"C:\ProgramData\HeartOfTheRain")
APP = Path(r"C:\Apps\HeartOfTheRain\Campaign297\Backend")
sys.path.insert(0, str(APP))


def service_stopped(name):
    output = subprocess.run(["sc.exe", "query", name], capture_output=True,
                            text=True, timeout=10, check=True).stdout
    return "STOPPED" in output and "RUNNING" not in output


def run(mode):
    if mode == "private":
        root = ROOT / "Review297OwnedCopy"
        manifest = root / "manifest.json"
        report = root / "localservice-start-probe.json"
    elif mode == "live":
        if not service_stopped("HOTRStaging") or not service_stopped("HOTRCaddy"):
            raise RuntimeError("live_services_not_stopped")
        root = ROOT / "staging-data"
        manifest = ROOT / "services/staging-manifest.json"
        report = root / ".review297-live-start-probe.json"
    else:
        raise RuntimeError("invalid_mode")
    if report.exists():
        raise RuntimeError("probe_report_exists")
    import uvicorn
    from hotr_backend import campaign_owned_runtime276 as owned
    from hotr_backend.staging105 import StagingError
    run_id = uuid.uuid4().hex
    authority = Path(json.loads(manifest.read_text(encoding="utf-8"))["dataDirectory"])
    rendezvous = authority / ("rendezvous-" + run_id + ".json")
    observed = {}
    original = uvicorn.Server

    class ControlledServer(original):
        def __init__(self, config):
            super().__init__(config)
            observed["server"] = self

    def monitor():
        deadline = time.monotonic() + 25
        while time.monotonic() < deadline:
            if rendezvous.is_file():
                observed["rendezvousSeen"] = True
                try:
                    address = json.loads(rendezvous.read_text(encoding="utf-8"))
                    origin = "http://127.0.0.1:" + str(address["port"])
                    with urlopen(origin + "/readyz", timeout=2) as response:
                        observed["lastHttpStatus"] = response.status
                        if response.status == 200 and json.load(response).get("status") == "ready":
                            observed["ready"] = True
                            break
                except HTTPError as error:
                    observed["lastHttpStatus"] = error.code
                except (OSError, ValueError, KeyError):
                    pass
            time.sleep(0.1)
        if "server" in observed:
            observed["server"].should_exit = True

    uvicorn.Server = ControlledServer
    thread = threading.Thread(target=monitor, daemon=True)
    thread.start()
    try:
        owned.start(manifest, run_id=run_id)
        result = {"status": "PASS_LOCAL_SERVICE_START" if observed.get("ready") else "BLOCKED",
                  "code": "ready" if observed.get("ready") else
                  "http_" + str(observed["lastHttpStatus"]) if "lastHttpStatus" in observed
                  else "socket_not_ready", "mode": mode}
    except Exception as error:
        detail = None
        if isinstance(error, sqlite3.OperationalError):
            value = str(error).lower()
            for phrase, label in (("database is locked", "database_locked"),
                                  ("readonly database", "readonly_database"),
                                  ("unable to open database file", "database_open_failed"),
                                  ("no such table", "missing_table"),
                                  ("no such column", "missing_column"),
                                  ("disk i/o error", "disk_io_error")):
                if phrase in value:
                    detail = label
                    break
            if detail == "missing_table":
                table = re.search(r"no such table: ([a-z_][a-z0-9_]*)$", value)
                if table:
                    detail += "_" + table.group(1)
        result = {"status": "BLOCKED", "code": error.code if isinstance(error, StagingError)
                  else type(error).__name__, "mode": mode,
                  "sqliteCode": getattr(error, "sqlite_errorname", None),
                  "detail": detail, "rendezvousSeen": observed.get("rendezvousSeen", False)}
    finally:
        if "server" in observed:
            observed["server"].should_exit = True
        thread.join(timeout=5)
        uvicorn.Server = original
    if rendezvous.exists():
        result = {"status": "BLOCKED", "code": "rendezvous_not_removed", "mode": mode}
    report.write_text(json.dumps(result) + "\n", encoding="utf-8")
    return 0 if result["status"] == "PASS_LOCAL_SERVICE_START" else 1


if __name__ == "__main__":
    try:
        raise SystemExit(run(sys.argv[1] if len(sys.argv) == 2 else ""))
    except Exception as error:
        code = str(error) if type(error) is RuntimeError and str(error).replace("_", "").isalnum() else type(error).__name__
        print(json.dumps({"status": "BLOCKED_PROBE", "code": code}))
        raise SystemExit(1) from None
