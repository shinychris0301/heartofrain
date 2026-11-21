# Review 297 — guarded campaign service cutover

12 November 2026. The Windows VPS now runs the owner-bound schema 126 campaign service with the current 50-level catalog and both retained and new replay workers. This is a **backend cutover**, not a RuStore APK release. The public API still reports `mode: staging` and `productionEnabled: false`.

## Compatibility gate

The signed v313 client cannot resolve the new hashes for Levels 1–15, so it must not receive the new catalog on its ordinary reservation route. The hosted service uses `legacyReserveDefault: true`: `/v1/attempts/reserve` binds to the retained catalog and worker, while `/v1/attempts/reserve-versioned` requires a new client's explicit level hash and binds to the new worker. The published client does not call a separate level-catalog endpoint. The [private-copy HTTP rehearsal](../../Verification/Evidence/Review297/OwnedCopyCompatibility.json) committed old and new replay paths, checked restart routing and rejected rollback after a new reservation. It used only copied player authority; no synthetic reservation was made on the live service.

## Live switch and checks

The candidate archive contained 273 hash-verified files. A stopped-service backup was taken before schema migration. The first two guarded switch attempts failed readiness and restored schema 125 and the old service. A LocalService startup diagnostic found the cause: the older live authority lacked `perf136_maintenance`, which the new wallet reads. A private trial on an exact stopped-service backup proved that preparing the performance objects leaves original game tables unchanged and that rollback removes those objects and restores the original digest. The prepared switch then:

1. Stopped the public Caddy route and old staging service.
2. Backed up 231 attempts, prepared the required performance objects and migrated to schema 126.
3. Started the exact owned launcher as `NT AUTHORITY\LocalService` for a private readiness precheck.
4. Switched the service XML, started the new service, checked readiness, and reopened Caddy.

The [cutover receipt](../../Verification/Evidence/Review297/LiveCutover.json) records `PASS_LIVE297`, 231 retained attempts, the original and new worker approvals, and the stopped-service backup hash. Public HTTPS `/readyz` returned `{"status":"ready"}` and `/healthz` returned `{"status":"ok","mode":"staging","productionEnabled":false}` after the switch. A separate hosted postcheck again reported schema 126, 231 attempts and `legacyReserveDefault: true`.

The old service files and worker remain available. The rollback script is fenced after any new player write; it must not restore the old database over new attempts. The failed diagnostic copies and backups remain restricted on the VPS for recovery analysis.

## Remaining release gate

The newly authored Levels 1–50 are available only to a client that sends versioned reservations. No new signed APK was built or installed in this review. The phone currently has a measurement build at Android code 316; the latest documented release APK is code 313. Before a RuStore update, synchronize the reviewed Unity source into an isolated E: release snapshot, choose a code above 317, build with the protected signing wrapper, and test actual new-level reservations and replay on an emulator and physical device. Human difficulty and exact reference-app parity remain open.
