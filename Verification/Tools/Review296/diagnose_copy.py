"""Print safe aggregate diagnostics for the failed private owned-copy attempt."""

from contextlib import closing
import asyncio
import json
from pathlib import Path
import re
import sqlite3
import sys


INPUTS = Path(r"C:\ProgramData\HeartOfTheRain\Review295Inputs")
ROOT = Path(r"C:\ProgramData\HeartOfTheRain\Review296OwnedCopy")
sys.path.insert(0, str(INPUTS / "Backend"))
from hotr_backend import staging105 as staging  # noqa: E402
from hotr_backend import staging_sdk126 as sdk  # noqa: E402
from hotr_backend import campaign_owned_runtime276 as owned  # noqa: E402

staging.CONFIG = Path(r"C:\Apps\HeartOfTheRain\Monetization126\Backend\config")


def status(call):
    try:
        value = call()
        return value if isinstance(value, dict) else "pass"
    except Exception as error:
        code = str(error)
        return code if re.fullmatch(r"[a-z0-9_]{1,100}", code) else type(error).__name__


def main():
    path = ROOT / "Authority/authority.sqlite3"
    result = {"databaseExists": path.is_file(), "manifestExists": (ROOT / "manifest.json").is_file(),
              "receiptExists": (ROOT / "receipt.json").is_file()}
    if path.is_file():
        with closing(sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)) as db:
            result["schema"] = db.execute("SELECT version FROM schema_info").fetchone()[0]
            result["attempts"] = db.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
            result["replayOperations"] = db.execute("SELECT COUNT(*) FROM replay_operations").fetchone()[0]
            result["replayOperationStates"] = dict(db.execute(
                "SELECT state,COUNT(*) FROM replay_operations GROUP BY state"))
            result["versionTable"] = bool(db.execute(
                "SELECT 1 FROM sqlite_master WHERE name='campaign_attempt_version126'").fetchone())
            if result["versionTable"]:
                result["bindingsByProvenance"] = dict(db.execute(
                    "SELECT provenance,COUNT(*) FROM campaign_attempt_version126 GROUP BY provenance"))
    if result["manifestExists"]:
        manifest = ROOT / "manifest.json"
        result["sdkReady"] = status(lambda: sdk.require_sdk_ready(manifest))
        if result.get("schema") == 126:
            result["ownedPreflight"] = status(lambda: owned.preflight(manifest))
            def open_context():
                with owned.application_context(manifest) as app:
                    async def request():
                        import httpx
                        async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                                     base_url="http://owned-copy.local") as client:
                            reply = await client.get("/readyz")
                            payload = reply.json()
                            return {"status": "pass", "readyCode": reply.status_code,
                                    "readyState": payload.get("status", "missing")}
                    return asyncio.run(request())
            result["ownedContext"] = status(open_context)
    print(json.dumps(result, sort_keys=True))


if __name__ == "__main__":
    main()
