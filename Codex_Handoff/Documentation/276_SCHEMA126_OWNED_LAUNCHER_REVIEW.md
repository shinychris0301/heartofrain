# Review 276 — owned schema 126 launcher

10 November 2026. This implements the next **local service gate** after the hosted stopped-copy rehearsal in Review 275. It has **not** been staged or started on the VPS. The hosted authority remains schema 125 with the original catalog, worker and APK.

## Behavior

`Backend/hotr_backend/campaign_owned_runtime276.py` adds an explicit `preflight` and `start` launcher for an already migrated staging owner. It reuses the existing staging owner marker, SDK commerce policy, process runtime lock, control lock and loopback socket. It never migrates a database or selects itself from the ordinary SDK125 launcher. The active catalog file must have the SHA-256 pinned in `.hotr-campaign276.json` inside the owned data directory. The existing manifest pins the retained old worker; the campaign config pins a distinct new worker. Both full bundles are verified, and all 50 new catalog levels must match the new worker's hashes and move counts.

Startup requires the exact schema 126 object set and checks every attempt's immutable version row against its saved level, initial moves, worker approval and replay pins. A closed attempt without replay proof remains `terminal_no_replay`. A missing old worker, missing binding, changed catalog/config, schema 125, or concurrent owner fails before the listener is served. The new permit keeps request work fenced and periodically rechecks owner and config. Shutdown waits for background replay dispatchers to exit before releasing the owner lock.

The API now accepts only this launcher's exact private permit type to enable the schema 126 adapter with social and SDK commerce enabled. New reservations insert an attempt and `new_reservation` version row in one wallet transaction; existing attempts route by their saved binding. Both workers share the database's single replay-worker slot. The old SDK125 entry point remains unchanged and rejects schema 126.

The campaign config fields are `version`, `catalogFile`, `catalogSHA256`, `oldApprovalSHA256`, `newBundle`, `newApprovalFile`, and `newApprovalSHA256`. The old approval must equal the retained worker in the staging manifest. The new approval must differ. All paths are absolute local paths; on the VPS they belong in restricted service/operator storage, not in the repository. No credentials or payment tokens belong in the config.

## Local checks

- Six `-W error` tests passed on disposable E: owned authorities: schema 125 rejection, changed catalog rejection, distinct-worker pinning, old/new HTTP replay, atomic new reservation, restart routing, missing old worker, concurrent launcher rejection, config-change closure and background dispatcher shutdown.
- One of those six tests uses the **actual retained and new Windows Unity replay executables** with a synthetic schema 126 owned authority. An old saved Level 1 attempt and a newly reserved Level 1 attempt each completed HTTP replay through their respective approved worker. The synthetic old catalog changes only Level 17 hash/moves to match the retained worker; no hosted catalog was touched.
- Twenty-three focused migration, copy-routing, disk-rehearsal and launcher tests passed together with warnings treated as errors. Fifty-seven existing SDK125 launcher, versioned runtime, and replay-service regression tests also passed. Those existing tests emit one Starlette `TestClient` deprecation warning.
- A broad backend discovery run was interrupted after eight minutes without a result; its coverage is **not** claimed. The focused and neighboring regression sets above completed successfully.
- Most launcher fault tests use scripted workers; one integration test uses both actual Unity workers. This review does not establish a hosted schema 126 startup, production payment, Android or human playtest.

## Remaining cutover work

Before any hosted activation, package and verify the new worker in a restricted VPS directory, create the exact pinned config, repeat the current history audit while the service is stopped, and create a fresh backup. Rehearse schema 126 startup and old/new HTTP replay on a **VPS disk copy** with the actual worker binaries and owned files. Then define and test a cutover/rollback runbook that cannot overwrite newer player activity. The Review 275 backup is a historical snapshot, not a restore point for later traffic. The Review 272 new worker has local candidate metadata, not an independent production approval. No service or APK change is authorized by this document alone.
