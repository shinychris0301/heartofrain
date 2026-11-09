# Review 142: victory handoff and in-level tool purchases

## Findings and changes

- The M68 victory and chapter players deactivated their overlay before calling the Home completion callback. Their final transparent frames could therefore expose the won board. The win flow now hides the settled gameplay object and presents non-interactive Home underneath the celebration in the same frame. Both celebration players keep their canvas active until the completion callback returns; the reward reveal still starts only after that callback settles the flow.
- Empty in-level Hammer, Axe, Ram and Atlas buttons were disabled. They now show a `+` badge and open a confirmation modal. The provisional prices approved by the owner are 300, 400, 500 and 600 coins respectively. Purchase grants one tool; the player taps again to use it. No board command or move is taken by the purchase itself.
- The local profile debits coins and credits one tool in one saved revision, with a durable command receipt. A retried command returns the same receipt. The managed server wallet has an equivalent authenticated, idempotent `/v1/attempts/{attempt_id}/tools/buy` operation. Its Unity request is journalled and reconciled before another financial command.

## Verification

- Backend `tests.test_wallet`: 28 tests pass, including the new four-price, restart, duplicate-command and ended-attempt cases. A broad discovery invocation executed 1,061 tests and reported one *test-loader import error* because it loaded a package-relative test as a top-level module; the affected `tests.test_leaderboard_refresh115` module then passed all eight tests when invoked by package name. No assertion failure was reported in the broad run.
- Unity 6 isolated Editor: `ToolPurchase142Verification.Run` passes for local atomic debit, replay after repository reload, and insufficient-balance rollback. `M68PlaybackSmoke.Run` passes with added checks that the regular and chapter celebration canvases remain active during their completion callbacks. See `Verification/Evidence/Review142/M68_Play_Smoke.json`.
- Signed, non-debug Android sandbox v146 built with zero errors and three existing Yandex dummy-callback warnings. Build receipt: `Verification/Evidence/Review142/NativeBuild146.json`. Installed on the realme RMX3938. Launch returned to Level 11 Home with 1,250 coins and 5/5 lives, matching the pre-update screen, and scoped AndroidRuntime/Unity error logcat was empty. Captures: `BeforeInstall.png`, `AfterLoadHome146.png`.
- The VPS operator ran the guarded `-Check` against staging hashes `wallet.py` `BB0A377A...A235` and `api.py` `F7C32772...FF79`, then deployed the patch. The script reported `DEPLOY PASS`, local readiness, and the new OpenAPI route; backup is `C:\ProgramData\HeartOfTheRain\Review142Backup\20261102142431`. The PC's external HTTPS path still times out, so an independent external route read was not obtained in this turn.

## Remaining acceptance

- A zero-stock purchase has not yet been completed through the deployed staging backend on Android. The route has been deployed and locally checked on the VPS, but the real phone session currently has tools in stock and was left unchanged.
- The current saved phone profile still has tools in stock. The zero-stock purchase modal and a natural victory-to-Home transition have not yet been captured on Android. Editor lifecycle and wallet tests do not substitute for those two device observations.
