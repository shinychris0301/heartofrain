# Review 296 — VPS owned-copy runtime gate

12 November 2026. The Review 295 restricted snapshot was used to start a **private** schema 126 campaign authority on the Windows VPS. The live `HOTRStaging` service, database, catalog and replay worker were not switched.

## Finding and correction

The first private run migrated the copied database and passed the schema 126 ownership preflight, but `/readyz` returned 503. `database_write_ready` selected schema 125 whenever SDK commerce was enabled. The campaign authority requires both SDK commerce and schema 126, so the check was using the wrong expected schema. [readiness.py](../../Backend/hotr_backend/readiness.py) now selects schema 126 first for a campaign authority, then schema 125 for an ordinary SDK authority. The correction is in the E: source and was hash-matched in the separate VPS input copy; the live backend source was not edited. The first failed private copy was retained for diagnosis.

## Private VPS result

The corrected run built a fresh owner-bound copy with its own marker, SDK policy and database identity, then used the actual `campaign_owned_runtime276` ASGI context. The [aggregate receipt](../../Verification/Evidence/Review296/OwnedCopyResult.json) records 231 copied attempts plus two synthetic test attempts. All 216 replay-proof bindings, 15 terminal no-replay bindings and the new synthetic old-worker binding passed. The old and new HTTP replay requests committed, a new reservation bound to the new worker, both routes survived a runtime restart, and rollback was refused after the new reservation. No token, player ID, receipt ID or copied database was brought to the PC.

The [private socket result](../../Verification/Evidence/Review296/PrivateSocketResult.json) also exercised the actual Uvicorn `start` path on a temporary loopback port: `/readyz` returned HTTP 200, `/healthz` reported staging, and shutdown completed cleanly. The private test used the restricted `Review296OwnedCopyB` data directory and did not expose a public port.

The [postrun live check](../../Verification/Evidence/Review296/LivePostRun.json) confirms `HOTRStaging` Running/ready, schema 125, 231 attempts, and the original catalog and worker hashes. The live catalog remains inactive.

## Verification and remaining gate

Local Python tests passed: 12 owned/SDK readiness tests and 29 ordinary-readiness/production-runtime tests. The owned-runtime test now asserts `/readyz` is HTTP 200 both before and after its restart. The VPS result proves a private startup and replay route, not a live migration, public traffic switch, signed APK, or human balance. The next release gate is a fresh cutover-time backup and a guarded schema 126 service switch using a newly packaged backend that includes this readiness fix. Rollback is allowed only before new player writes; after a new reservation, the versioned authority and both worker bundles must remain available. The Review 294 worker warning and human balance of Levels 8–14 remain open.
