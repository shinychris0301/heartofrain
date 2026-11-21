"""Print aggregate campaign binding counts only; never print player or attempt IDs."""
import json
from pathlib import Path
import sqlite3

database = Path(r"C:\ProgramData\HeartOfTheRain\staging-data\authority.sqlite3")
with sqlite3.connect(database.as_uri() + "?mode=ro", uri=True) as db:
    rows = db.execute("""SELECT provenance, level, approval_sha256, COUNT(*)
                         FROM campaign_attempt_version126
                         WHERE provenance='new_reservation'
                         GROUP BY provenance, level, approval_sha256
                         ORDER BY level""").fetchall()
    total = db.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
print(json.dumps({"attempts": total, "newBindings": [
    {"level": level, "approvalSHA256": approval, "count": count}
    for _, level, approval, count in rows]}, sort_keys=True))
