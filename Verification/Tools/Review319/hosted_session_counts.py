"""Read-only aggregate identity activity; never print player or session IDs."""
import json
from pathlib import Path
import sqlite3
import time

database = Path(r"C:\ProgramData\HeartOfTheRain\staging-data\authority.sqlite3")
now = int(time.time())
with sqlite3.connect(database.as_uri() + "?mode=ro", uri=True) as db:
    players = db.execute("SELECT COUNT(*) FROM players").fetchone()[0]
    sessions, used_recently, newest = db.execute(
        "SELECT COUNT(*), SUM(CASE WHEN last_used_at>=? THEN 1 ELSE 0 END), "
        "MAX(last_used_at) FROM identity_sessions", (now - 900,)
    ).fetchone()
    operations, recent_operations, latest_operation = db.execute(
        "SELECT COUNT(*), SUM(CASE WHEN created_at>=? THEN 1 ELSE 0 END), "
        "MAX(created_at) FROM identity_operations", (now - 900,)
    ).fetchone()
    recent_purposes = dict(db.execute(
        "SELECT purpose, COUNT(*) FROM identity_operations WHERE created_at>=? "
        "GROUP BY purpose ORDER BY purpose", (now - 900,)
    ).fetchall())
print(json.dumps({
    "now": now,
    "players": players,
    "sessions": sessions,
    "sessionsUsedLast15m": used_recently or 0,
    "newestSessionUse": newest or 0,
    "identityOperations": operations,
    "identityOperationsLast15m": recent_operations or 0,
    "newestIdentityOperation": latest_operation or 0,
    "recentPurposes": recent_purposes,
}, sort_keys=True))
