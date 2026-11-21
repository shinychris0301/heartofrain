"""Private copied-authority startup probe; writes a sanitized result only."""

import json
import os
from pathlib import Path
import sys


ROOT = Path(r"C:\ProgramData\HeartOfTheRain\Review297OwnedCopy")
APP = Path(r"C:\Apps\HeartOfTheRain\Campaign297\Backend")
sys.path.insert(0, str(APP))


def main():
    try:
        from hotr_backend import campaign_owned_runtime276 as owned
        from hotr_backend import staging105 as staging
        from hotr_backend.staging105 import StagingError
        manifest = staging.read_manifest(ROOT / "manifest.json")
        original = dict(os.environ)
        try:
            os.environ.clear()
            os.environ.update(staging.child_environment(manifest, original))
            with owned.application_context(ROOT / "manifest.json") as app:
                code = "ready" if app.state.replay_broker is not None else "broker_missing"
        finally:
            os.environ.clear()
            os.environ.update(original)
        result = {"status": "PASS_LOCAL_SERVICE_COPY" if code == "ready" else "BLOCKED", "code": code}
    except Exception as error:
        result = {"status": "BLOCKED", "code": error.code if isinstance(error, StagingError)
                  else type(error).__name__}
    (ROOT / "localservice-probe.json").write_text(json.dumps(result) + "\n", encoding="utf-8")
    return 0 if result["status"] == "PASS_LOCAL_SERVICE_COPY" else 1


if __name__ == "__main__":
    raise SystemExit(main())
