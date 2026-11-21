"""Exercise the owned schema126 Uvicorn start on a private VPS authority."""

from contextlib import closing
import json
from pathlib import Path
import sqlite3
import sys
import threading
import time
import uuid
from urllib.request import urlopen


INPUTS = Path(r"C:\ProgramData\HeartOfTheRain\Review295Inputs")
ROOT = Path(r"C:\ProgramData\HeartOfTheRain\Review297OwnedCopy")
sys.path.insert(0, str(INPUTS / "Backend"))
from hotr_backend import staging105 as staging  # noqa: E402
from hotr_backend import campaign_owned_runtime276 as owned  # noqa: E402
import uvicorn  # noqa: E402

staging.CONFIG = Path(r"C:\Apps\HeartOfTheRain\Monetization126\Backend\config")


def main():
    manifest = ROOT / "manifest.json"
    receipt = json.loads((ROOT / "receipt.json").read_text(encoding="utf-8"))
    if receipt.get("status") != "PASS_VPS_OWNED_COPY_HTTP_ROUTES":
        raise RuntimeError("prior_private_copy_not_verified")
    m = staging.read_manifest(manifest)
    if m.port != 0 or m.data_directory != ROOT / "Authority":
        raise RuntimeError("private_loopback_manifest_required")
    with closing(sqlite3.connect((m.data_directory / staging.DATABASE).as_uri() + "?mode=ro", uri=True)) as db:
        if db.execute("SELECT version FROM schema_info").fetchone() != (126,):
            raise RuntimeError("private_schema126_required")

    run_id = uuid.uuid4().hex
    rendezvous = m.data_directory / ("rendezvous-" + run_id + ".json")
    observed = {}
    original_server = uvicorn.Server

    class ObservedServer(original_server):
        def __init__(self, config):
            super().__init__(config)
            observed["server"] = self

    def probe():
        deadline = time.monotonic() + 25
        try:
            while time.monotonic() < deadline:
                if rendezvous.is_file():
                    data = json.loads(rendezvous.read_text(encoding="utf-8"))
                    if data.get("schemaVersion") != 126 or data.get("host") != "127.0.0.1":
                        raise RuntimeError("private_socket_rendezvous_invalid")
                    origin = "http://127.0.0.1:" + str(data["port"])
                    try:
                        with urlopen(origin + "/readyz", timeout=2) as response:
                            ready = response.status == 200 and json.load(response).get("status") == "ready"
                        with urlopen(origin + "/healthz", timeout=2) as response:
                            health = json.load(response)
                        if ready and health.get("mode") == "staging" and health.get("productionEnabled") is False:
                            observed["httpPassed"] = True
                            break
                    except OSError:
                        pass
                time.sleep(0.1)
            if not observed.get("httpPassed"):
                observed["error"] = "private_socket_http_not_ready"
        except Exception:
            observed["error"] = "private_socket_probe_failed"
        finally:
            if "server" in observed:
                observed["server"].should_exit = True

    uvicorn.Server = ObservedServer
    monitor = threading.Thread(target=probe, name="private-socket-probe", daemon=True)
    monitor.start()
    try:
        owned.start(manifest, run_id=run_id)
    finally:
        if "server" in observed:
            observed["server"].should_exit = True
        uvicorn.Server = original_server
        monitor.join(timeout=5)
    if observed.get("error") or not observed.get("httpPassed") or rendezvous.exists():
        raise RuntimeError(observed.get("error", "private_socket_shutdown_incomplete"))
    result = {"status": "PASS_PRIVATE_UVICORN_SOCKET", "schema": 126,
              "readyHttp200": True, "healthStaging": True,
              "loopbackOnly": True, "gracefulShutdown": True}
    print(json.dumps(result, sort_keys=True))


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        code = str(error)
        if not (type(error) is RuntimeError and code.isascii() and
                code.replace("_", "").isalnum() and len(code) <= 100):
            code = type(error).__name__
        print(json.dumps({"status": "BLOCKED_PRIVATE_SOCKET", "code": code}))
        raise SystemExit(1) from None

