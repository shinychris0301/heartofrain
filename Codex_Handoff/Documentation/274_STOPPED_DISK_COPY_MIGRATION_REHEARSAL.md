# Review 274 — stopped SDK125 disk-copy migration rehearsal

**Follow-up:** [Review 275](275_HOSTED_STOPPED_COPY_HISTORY_REHEARSAL.md) applied the guarded copy-only disk rehearsal to a fresh backup of the actual hosted 231-attempt authority. The production owner/launcher and cutover are still pending.

10 November 2026. The VPS authority, service, hosted catalog, workers and production APK were not changed. This step exercises SQLite's **file-backed** schema125→126 transaction and rollback on fresh disposable copies under `E:\Projects\Heart_of_the_Rain\.verification-cache`.

The new [disk-copy rehearsal](../../Backend/hotr_backend/campaign_disk_rehearsal274.py) opens its source read-only, verifies exact SDK125 schema and integrity, makes an online SQLite backup, then makes a separate working file. It checks logical data digests across source, backup and working file, and requires distinct paths that are all inside the E: verification cache. A nonce lock prevents two rehearsals from owning the same working directory. Neither the API nor service startup imports this module.

The working file runs the same transactional history classification as the existing memory rehearsal: replay-proof attempts, active attempts routed to the retained old worker, and closed attempts with no replay. The migration rechecks the original data digest after acquiring the SQLite writer lock. It validates exact schema126, foreign keys, SQLite integrity, attempt counts and preserved old-table data before commit. The backup remains SDK125. Pre-traffic rollback drops only the new binding objects, restores SDK125, and checks the original digest; it rechecks for new reservations inside the rollback transaction. Any `new_reservation` refuses rollback and leaves schema126 and the attempt intact.

## Verification

- Nine file/memory migration tests passed with warnings treated as errors. The six new disk tests cover backup and reopen, commerce-field preservation, pre-traffic rollback, refusal after a new reservation or changed old data, a post-DDL validation failure that rolls the SQLite transaction back, wrong worker-proof rejection, exclusive lock ownership, and the E: path guard.
- The three existing memory migration tests and eight schema126 routing tests passed with warnings treated as errors (**17 focused tests total**).
- Existing SDK commerce, staging runtime and replay-service suites passed (**69 tests**). These older tests emit an existing Starlette `httpx` deprecation warning; the new tests do not.

The file-backed source in these tests is a **synthetic SDK125 fixture with three attempts**, not a fresh backup of the hosted 231-attempt authority. The actual VPS cutover still needs a stopped service and writer-owner check, fresh hosted audit and worker verification, an on-disk hosted backup and migration rehearsal, a production launcher that holds the authority lock and routes both workers, and post-cutover recovery. The previous hosted in-memory audit is stale for a cutover and must be rerun. No user device or payment test was part of this step.
