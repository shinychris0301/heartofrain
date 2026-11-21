# Review 247 - versioned campaign history gate

## What changed

The Review246 Android candidate uses 35 level definitions that differ from
`Backend/config/levels.json`. The backend cannot safely switch its single
replay worker or catalog while old attempts exist. The experimental
`staging_versioned_replay117` adapter already binds new attempts atomically in
schema16, but the existing empty-history upgrade explicitly refuses a
database with gameplay history. The current SDK commerce database may instead
be schema125. No migration from that schema or historical worker attribution
has been approved.

`Backend/hotr_backend/campaign_history_audit247.py` is a read-only inventory
for a **standalone SQLite backup**. It validates schema15, schema16, or
SDK125; compares each attempt's level hash and initial move budget against the
active catalog and the Review245 candidate; and counts active attempts,
unbound attempts, replay mismatches, unfinished operations, and occupied
worker slots. It reports counts and a snapshot hash, never player, attempt,
purchase, or credential identifiers. It refuses a file with SQLite sidecars.
The output always sets `migrationReady` to false, because a hash match cannot
prove which approved replay worker was used historically.

Example on a separately created, stopped/backup-produced database snapshot:

```powershell
$env:PYTHONPATH = 'E:\Projects\Heart_of_the_Rain\Backend'
& 'E:\Projects\Heart_of_the_Rain\Backend\.venv\Scripts\python.exe' -m hotr_backend.campaign_history_audit247 `
  --snapshot 'E:\private\authority-backup.sqlite3' `
  --active-catalog 'E:\Projects\Heart_of_the_Rain\Backend\config\levels.json' `
  --candidate-catalog 'E:\Projects\Heart_of_the_Rain\Verification\Campaign\MatchAdaptation245\ServerLevelCatalog.DRAFT.json'
```

Use the existing owned SQLite backup process to create the input. Do not copy
the database file directly while the service writes to it, and do not place
the backup or its output in Git. The example snapshot path is illustrative;
no such VPS backup was accessed in this review.

## Verification

- Eight new audit tests cover empty and occupied schema15 snapshots, the
  changed-level candidate, unknown hashes, missing schema16 bindings,
  SDK125, sidecar rejection, and a held worker slot.
- The focused audit, existing cutover, registry, and versioned-broker suites
  passed **26 tests** on the E: Python environment. A third-party
  `StarletteDeprecationWarning` appeared from FastAPI TestClient; it did not
  fail the tests and is unrelated to this audit.
- The tests used an E: temporary directory. The audit made no request to the
  VPS and changed no database, player profile, APK, or published catalog.

## Next gate

Run this audit on an owned backup of the actual hosted authority and record
the counts privately. If history is present, establish historical worker
provenance from operator records; do not infer it from a level hash. Prepare
and sign the new approved replay bundle, add an explicit migration for the
actual hosted schema, and rehearse old/new attempt settlement and rollback on
a copy of that database. Only then consider activation. Android Levels 2-15
and a physical-device check of the Review246 balance remain open separately.
