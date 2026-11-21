"""Report only presence of the performance table in live and private authority."""

from contextlib import closing
import json
from pathlib import Path
import sqlite3


for label, path in (
    ("live", Path(r"C:\ProgramData\HeartOfTheRain\staging-data\authority.sqlite3")),
    ("private", Path(r"C:\ProgramData\HeartOfTheRain\Review297OwnedCopy\Authority\authority.sqlite3")),
):
    with closing(sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)) as database:
        result = {"place": label,
                  "schema": database.execute("SELECT version FROM schema_info").fetchone()[0],
                  "maintenanceTable": bool(database.execute(
                      "SELECT 1 FROM sqlite_master WHERE type='table' "
                      "AND name='perf136_maintenance'").fetchone()),
                  "performanceObjects": database.execute(
                      "SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'perf136_%'").fetchone()[0]}
    print(json.dumps(result, sort_keys=True))
