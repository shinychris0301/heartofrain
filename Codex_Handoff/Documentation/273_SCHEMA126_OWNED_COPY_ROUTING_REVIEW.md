# Review 273 - schema126 routing on an owned copy

**Follow-up:** [Review 274](274_STOPPED_DISK_COPY_MIGRATION_REHEARSAL.md) added a guarded file-backed backup, schema126 migration and pre-traffic rollback rehearsal on a synthetic E: SDK125 fixture. The hosted authority still needs a fresh stopped, owner-verified backup and rehearsal.

10 November 2026. The VPS service, SDK125 authority, hosted catalog and worker, and production APK remain unchanged. This review exercises the next cutover component on a disposable E: database copy. It is **not a production migration or service deployment**.

## Versioned attempt handling

The proposed [schema126 migration](../../Backend/hotr_backend/campaign_history_migration271.py) now permits a `new_reservation` provenance for attempts created after a catalog switch. Historical migration still records `replay_proof`, `future_legacy_route` and `terminal_no_replay` separately. Its in-memory rollback refuses a copy containing any new reservation, even if a caller supplies a digest: reverting that copy to SDK125 would strand the new attempt. The previous VPS rehearsal in Review 271 used the earlier table definition; it must be rerun against this amended schema before a real cutover.

The [binding adapter](../../Backend/hotr_backend/campaign_versioned_replay273.py) commits each new attempt and its immutable worker version in one wallet transaction. Existing active attempts select their saved old worker; new reservations select the draft-catalog worker. Closed attempts without replay remain readable through the wallet but cannot be sent to a replay worker. Broker commits recheck the binding and worker proof before a paid tool debit. The existing experimental bound broker now initializes its queue state explicitly.

The [isolated ASGI context](../../Backend/hotr_backend/campaign_copy_runtime273.py) accepts only a prepared schema126 copy under this project's E: `.verification-cache`. It requires an exclusive ownership lock, both verified workers, a disabled SDK-commerce test configuration and all historical bindings. [The API hook](../../Backend/hotr_backend/api.py) is private and requires that copy permit; the regular production launcher does not pass it. The context binds no socket, and requests after it closes return 503.

## Verification

On a migrated SDK125 copy with existing replayed, active and closed attempts, the new tests covered atomic reservation rollback, old/new replay dispatch, immutable version rows, a wrongly attributed worker proof during a paid tool operation, idempotent recovery, closed no-replay history, missing old worker, refusal of a schema126 file by the SDK125 opener, restart recovery, HTTP reserve/start/verify for both versions, and refusal of unbound attempts at startup. **11 focused migration/routing tests passed with warnings treated as errors.** Existing regression suites also passed: 8 staging bound-broker tests, 32 SDK tests, 24 staging/runtime tests and 33 replay-service tests. The existing Starlette `httpx` deprecation warning appears in those older TestClient suites; it does not come from the new routing tests.

Review 272's one Unity build warning was identified with an isolated report probe: [Unity reports](../../Verification/Evidence/Review273/WarningProbeBuild.json) that `-nographics` gives the empty model worker a null renderer, so SkyManager cannot update ambient/reflection probes. The worker runs no scene graphics; the independently tested executable hash is unchanged. This is not a C# compiler warning or replay-model error.

## Remaining gate

The copy context is not the owned VPS launcher. A live cutover still needs an operator-controlled on-disk backup, stopped SDK125-to-126 migration with fresh attempt/proof audit, a two-worker production manifest and lock-held dispatcher, rollback behavior that preserves any post-cutover new attempt, and a full restart/paid-settlement rehearsal with the actual approved Windows workers. The old worker must remain available as long as an old attempt can resume. No client build should be switched to the new server catalog before these checks pass.
