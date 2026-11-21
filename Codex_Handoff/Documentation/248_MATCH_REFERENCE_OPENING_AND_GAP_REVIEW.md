# Review 248 — recorded Match Villains opening and campaign gap

## What the project actually contains

`Verification/Evidence/MatchVillains237/ObservedLevels.json` records 25 completed consumer-game levels and a partial Level 26. Its screenshots/action journal are player-visible observations; they do not reveal the original game's tile generator, refill weighting, hidden obstacle HP, hint policy, or all later levels. The generated comparison is `Verification/Evidence/Review248/ObservedComparison.json`. Only nine of the 26 recorded openings have the same row and column counts as the current HOTR levels; only five have the same move budget. Level 21 has eight rows and Level 24 has eight columns, conflicting with the owner's approved nine-column, nine-to-eleven-row HOTR board rule. Literal level-for-level identity is not established by this evidence.

The largest early gaps are concrete: recorded Level 2 is 9 columns × 10 rows with 69 crates, while HOTR Level 2 is 9 × 9 with 21; recorded Level 3 starts with 40 crates and 30 moves, while HOTR has 18 crates and 38 moves. From Level 4 onward, the reference introduces floor syrup and later violet, coin and moving-object goals that do not have proven one-to-one HOTR equivalents. Copying their visible counters into HOTR's existing obstacle families would misrepresent the underlying rules.

## Implemented opening

Active `C01_L001.json` now uses the observed 9×9 full board, 30 moves, and 45 one-hit wooden crates across the lower five rows. Four gem rows occupy the top. The visible gem colors were transcribed from the recorded opening; one partly obscured cell remains inferred. The first recorded guided swap now changes the model HUD from 30 moves / 45 crates to 29 / 42. HOTR story, art bindings, board mask and matching rules remain its own.

The prior Review245 Level 1 JSON is retained byte-for-byte under `Resources/HOTR_LegacyLevels245` with its matching graphics binding. `VersionedLevel117` resolves that exact hash for saved attempts; unknown hashes continue to fail closed. The old 22-crate draft catalog remains in `MatchAdaptation245`; a separate 45-crate `MatchAdaptation248` catalog is **draft only**. Neither the VPS catalog nor the published APK was changed by this source update.

## Verification

- Unity 2022 native editor check: 535 passed, 0 failed (`.verification-cache/MatchExact248/Native/Native_Checks.json`).
- Native saved-attempt/graphics check: 466 passed (`.verification-cache/MatchExact248/Versioned/VersionedLevels117.json`).
- Native observed-opening check: 8 passed; 30/45 to 29/42 (`.verification-cache/MatchExact248/ActiveOpening.json`).
- Native Level 1 bounded solver: seven of eight samples won without extra moves or tools; one random-play sample ran out with five crates. This is a balance warning, not a human difficulty measure (`.verification-cache/MatchExact248/ActiveSolver/CampaignSolver117.json`).
- Read-only candidate catalog preflight passed; only Level 1 differs from the prior FTUE draft (`Verification/Evidence/Review248/CatalogPreflight.json`). No hosted database or replay worker was checked.
- Signed, internal Unity 6 Android preview `0.9.134` / code `300` built on E: with zero Unity build errors and warnings (`Verification/Evidence/Review248/Native.json`). `apksigner` verified the original release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. On a temporary LDPlayer Android user, the Start Level panel and live board showed 45 crates and 30 moves; the recorded swipe produced 29 moves / 42 crates. The installed captures are in `Verification/Evidence/Review248/Comparison.html`. The emulator owner retained its previous Level 8 and 300-coin profile after the in-place APK update; the temporary user was removed. No physical phone was connected for this review.
- On forced termination during that temporary user's Level 1 attempt, startup returned Home with one life spent; reopening Level 1 started a fresh 30/45 board. This matches the current `RecoverInterrupted` policy, which settles an ordinary started attempt as interrupted. It is not a resume test pass or evidence of Match Villains' interruption policy.

## Remaining work before rollout

Complete a human Level 1 playthrough and review the random-play failure before shipping. Levels 2–26 still differ in observed geometry, moves, objectives or mechanics, and Levels 27–50 have no direct reference observations. Recreate *observed* mechanics with HOTR's own art and first verify each board against native simulation and device play. For connected gameplay, complete the versioned server catalog and replay-worker migration described in Review247 before activating any new level hash. Do not claim exact Match Villains parity from the current captures.

The isolated Android import originally failed because a copied Unity `Library` cache had no valid asset bindings for this project path. Fresh import restored both gameplay assets and all 50 level references; the build then passed. The superseded 13.5 GiB copied cache remains at `.verification-cache/Review248/Candidate/LibraryCopiedForRecovery`: automatic approval review rejected its deletion as “blocked by policy.” It is regenerable and separate from the active `Game/Library`; it can be removed manually after review if storage is needed.

The implementation order is: (1) verify Level 1 on Android and tune its first-session completion rate; (2) author and test Levels 2–3 against their recorded crate patterns, including appropriate 9×10 art and masks for Level 2; (3) define original HOTR equivalents for reference floor, violet and later moving-object mechanics before changing Levels 4–26; (4) collect player-visible openings and completions for later levels, then use the same source-hash, solver, replay, and Android checks. The nine-column board requirement remains the governing constraint when reference geometry differs.
