# Review 271 — replay archive and SDK125 history rehearsal

**10 November follow-up:** Review 273 added a `new_reservation` value to the proposed schema126 version table and made rollback refuse a copy with new attempts. The original VPS rehearsal below predates that table-definition change; repeat it with the current code before any live migration. See [Review 273](273_SCHEMA126_OWNED_COPY_ROUTING_REVIEW.md).

10 November 2026. This continues [Review 270](270_WORKER_PROVENANCE_AND_MEMORY_REHEARSAL.md). The hosted catalog, service, authority database, and production APK remain unchanged.

## Retained old worker

The exact hosted replay worker was copied to the VPS private `C:\ProgramData\HeartOfTheRain\ReplayArchive271` directory with its approval and catalog. [The guarded archive script](../../Verification/Tools/Review271/archive_worker_vps.py) checked the active approval, all bundle files, pins, hosted Level 17, and catalog before and after copying. Its [receipt](../../Verification/Evidence/Review271/ArchivedWorker.json) records 176 approved files, 71,463,004 worker bytes, approval `cffc33ac…`, pins `f3603ca5…`, and hosted catalog `af6579bc…`. The archive is inactive; no service path or worker configuration was changed. This directory is on the Windows VPS, not the PC's C: build drive.

## Migration and rollback rehearsal

[The SDK125 history rehearsal](../../Backend/hotr_backend/campaign_history_migration271.py) is **not registered in the API, service launcher, or production migration path**. It accepts only an in-memory SQLite copy made with the online backup API and an independently verified old worker. It refuses pending replay work, an occupied worker slot, mismatched pins, missing or conflicting execution proofs, unknown attempt states, and inconsistent move budgets. It adds an immutable version table to the copy and distinguishes:

| Basis | Hosted attempts | Future behavior represented |
| --- | ---: | --- |
| `replay_proof` | 216 | Existing replay was executed by the retained approved worker. |
| `terminal_no_replay` | 14 | Closed Lost history has no replay worker claim. |
| `future_legacy_route` | 1 | Started attempt has no prior replay; its first future replay must use the retained old worker. |

The in-memory [VPS rehearsal result](../../Verification/Evidence/Review271/HistoryMigrationAndRollback.json) covered all 231 attempts. It changed the **copy** from schema125 to proposed schema126 and then back to exact SDK125. The logical digest of every original table, including SDK commerce data, stayed `000d2230…` throughout. The live authority was opened read-only, and `https://api.novamind-it.ru/readyz` returned `{"status":"ready"}` afterward.

Local tests covered a synthetic SDK125 database containing replayed, closed, and active attempts plus an SDK commerce order. They verified the three row types, immutable bindings, preserved commerce data, successful rollback, and fail-closed behavior for a wrong worker approval or rollback digest. The 11 campaign-history tests passed with warnings treated as errors. The separate archive test passed, including refusal when catalog bytes changed.

## Remaining cutover gates

The rehearsed schema126 is **not a deployed service schema**. The service still validates SDK125 and routes through one worker. Before any live migration or catalog activation, implement and test schema126-aware owned service startup, atomic version bindings for new reservations, old/new worker dispatch, closed-history read behavior, restart recovery, an owned on-disk backup and rollback procedure, and a newly built and approved worker bundle for the 50 updated levels. Re-audit the active attempt and all counts immediately before a stopped cutover. No player attempt was ended or modified here.
