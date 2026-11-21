# Review 295 — fresh VPS campaign disk-copy rehearsal

12 November 2026. The staging VPS at `api.novamind-it.ru` was checked over the previously verified Administrator SSH key. **No live schema, catalog, worker, APK or player attempt was changed.** The copied database and its backup stayed in restricted storage on the VPS; no player or payment records were transferred to the PC.

## Preparation and live preflight

The [E:-built transfer package](../../Verification/Evidence/Review295/InputPackage.json) contains the [Review 293 draft catalog](../../Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json), the Review 294 worker bundle and its local approval, and the backend Python sources needed for the copy test. The package SHA-256 was verified after transfer, and its 274 extracted files were checked against their individual hashes. The [VPS wrapper](../../Release/RuStore/WindowsVps/Review295HostedCopy.ps1) first ran without `-Run`: the staging service was Running/ready on schema 125; 231 attempts were present, no replay operation was pending, and the worker slot was free.

## Fresh snapshot and copy test

With `-Run`, the guarded wrapper briefly stopped `HOTRStaging`, waited for the process to exit, and made a fresh SQLite snapshot under `C:\ProgramData\HeartOfTheRain\Review295Backup\20261112071229`. Its ACL grants only SYSTEM and Administrators. The original service was restarted **before** migration or replay tests on the separate copy. The [snapshot receipt](../../Verification/Evidence/Review295/HostedSnapshot.json) pins SHA-256 `3b56eb7d204a064ba538ca66922380a71fb467ce9ea23e48ce8641cf9d5e52bf`.

The [VPS copy result](../../Verification/Evidence/Review295/HostedRehearsal.json) passed:

| Check | Result |
| --- | ---: |
| Attempts on the fresh copy | 231 |
| Existing attempts matching only old catalog / both / neither | 165 / 66 / 0 |
| Replay-proof bindings / future old routes / closed no-replay | 216 / 0 / 15 |
| Schema 126 history and worker-registry preflight | Pass |
| Old and new Level 14 Windows worker openings | Both `Playing`, distinct source hashes |
| Original vs rolled-back data digest | Identical (`b0ba543a…3e069ad`) |

The prior Review 275 snapshot had one future old-worker route and 14 closed no-replay records; this fresh snapshot has none and 15 respectively. The change is reported as an observed state transition, without attributing it to a specific player or cause.

The [independent post-run check](../../Verification/Evidence/Review295/HostedPostRun.json) confirms `HOTRStaging` Running/ready, live schema 125, 231 attempts, the original catalog hash `af6579bc…f96063dd84`, the original worker approval `cffc33ac…d8c43`, and the restricted backup ACL. The new catalog was not activated.

## Limits and next gate

The copy test exercised schema 126 migration, full historical binding validation, old/new worker dispatch, and pre-traffic rollback. It did **not** start `campaign_owned_runtime276` with a copied ownership marker and SDK payment policy, did not reserve or settle a new attempt through HTTP on the VPS copy, and did not prove a production cutover. The local owner-launcher tests passed 15 focused cases, including an actual two-worker run, but those are separate from this VPS result. The worker build still reports one unidentified warning, and the locally revised Levels 8–14 still need human balance review.

Next, construct a private VPS **owned** copy whose marker, SDK policy, database identity and proof all bind to the copied directory; run the actual schema 126 launcher and HTTP old/new attempt paths there. Then test the cutover runbook with a fresh backup and a rollback guard that refuses restoration after any new reservation or other player write. This Review 295 backup is a point-in-time rehearsal snapshot and must not be restored over later player activity.
