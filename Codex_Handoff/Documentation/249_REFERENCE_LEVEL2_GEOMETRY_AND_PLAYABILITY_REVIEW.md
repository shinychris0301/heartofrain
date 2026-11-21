# Review 249 — recorded Level 2 opening

**Follow-up:** Review250 completed Level 2 on isolated Android and retained the Level 3 unlock after restart. Its seed sweep shows that the reference's 49-crate total is possible in the current model, while the resulting power layout remains unverified; see `250_LEVEL2_REFILL_SWEEP_AND_ANDROID_COMPLETION.md`.

## Implemented

The active Level 2 now uses the recorded 9 columns × 10 rows, 30 moves, 69 one-hit crates, and a three-column, seven-row gem corridor. Its visible initial gem colors were transcribed from `Verification/Evidence/MatchVillains237/ObservedLevels.json`; the remaining cells are crates. The owner’s nine-column rule is retained. This changes Level 2 only; the authored story and other level definitions are unchanged.

The existing full rectangular board art is reused at its original 64-pixel cell scale. `GameplayScreen` draws the top ten contiguous rows of the approved 9×11 board texture between its original top and bottom frame strips and scales only the alpha mask to the new height. This is a runtime composition of the bound art, not a new raster asset. The prior 9×9 Level 2 JSON and 606×606 graphics binding are preserved under `HOTR_LegacyLevels249` for exact-hash saved attempts. The build guard verifies both retained post-117 archives.

The candidate backend catalog in `Verification/Campaign/MatchAdaptation249` is **draft only**. Its sole change from the Review248 draft is Level 2’s source hash and 69-crate goal. The hosted catalog, replay worker, and published APK were not changed by this catalog file.

## Verification and limits

- Unity 2022 native project checks: 535 passed, 0 failed.
- Exact-hash saved-attempt and graphics checks: 472 passed, including old 9×9 Level 2 checkpoint restore.
- Bounded native model search: Level 1 won on 29/30 seeds; Level 2 won on 29/30 seeds without paid tools or extra moves. Each remaining random-policy run reached zero moves with five crates. This is not a human difficulty measurement.
- Native first recorded Level 2 swap: accepted, 30→29 moves and 69→59 crates. The reference capture shows 69→49 after its cascades. Thus the visible opening is closer, but **the resolution rules are not identical**.
- Read-only catalog preflight passed: only Level 2 changes from the prior draft; no live database or worker was inspected.

The internal signed Android preview `0.9.135` / code `301` built with zero Unity build errors and warnings. `aapt` verified its package and version, and `apksigner` verified the existing release certificate. The APK SHA-256 is `3f63d6e74305daa890ae8b99bdd0ab4d0e22ff5989917ec69b94adec12eb0977`; it is an internal preview, not a RuStore submission artifact. Source, generated build, Gradle work and APK are on E:.

On an isolated LDPlayer Android user, Level 1 was played with ordinary swipes and generated on-board powers, without paid items or bottom tools. It completed with 21 moves remaining, unlocked Level 2, and credited 50 coins once (1,250 to 1,300). Level 2's start panel and live board showed 69 crates and 30 moves. The Android board has nine columns and ten rows; its cells and frame fit without visible spill or a seam. The recorded first Level 2 swap was accepted and settled at 29 moves / 55 crates. The reference recording settled at 29 / 49; the Android outcome therefore leaves a six-crate mechanics gap. The native model's 29 / 59 is a separate deterministic test, not the device result. The captures and side-by-side comparison are in `Verification/Evidence/Review249/Comparison.html`.

The active Level 2 attempt was then force-stopped to check restart. The preview returned Home with Level 2 still unlocked, 1,300 coins and 4/5 lives; the in-progress board did not resume. The game process log showed no Unity exception during this sample. After removing the isolated test user, LDPlayer's original user still showed Level 8, 300 coins and five lives. This is an emulator result, not a physical-device test or a completed Level 2 playthrough. The physical realme's saved Level 16 profile was not touched by this internal preview.

## Remaining work

Finish a Level 2 playthrough and investigate the six-crate difference after the recorded first move, especially power formation, cascade resolution and refill. Review the remaining one-in-thirty random-policy failures; these are not player failure rates. Level 3 and later observed reference mechanics remain separate work. Before any public rollout, migrate or version the hosted level catalog and replay worker using the Review247 history audit; otherwise a new client definition could disagree with server-authoritative attempts. The reference footage does not expose its refill distribution or other hidden rules, so exact parity remains unverified.
