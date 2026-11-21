# Review 422 — Level 15 treasure vault

17 November 2026. The owner approved Level 14 and requested the next level's test APK on the phone. This review covers Level 15 only; Level 16 has not started. The final separate test APK is installed on the physical realme in untouched manual mode for owner review.

## Reference and level definition

The retained native Match Villains `L015.json`, its hash-verified frames and the recorded run show nine columns, eleven rows, 89 active cells, 35 moves, 27 fixed two-layer crates and a seven-by-five lower vault. Objectives are three whole emeralds, twenty coins, 27 crates and 84 uncovered floor cells. Five initially painted cells remain under the vault. The mask, goals and move allowance are retained.

All 27 visible ordinary opening colors now follow the recorded opening through the four approved project tile identities. The first vault phase requires twenty Suns, then switches to Water Drops. The captured reference first shows fifteen on its blue phase, after a chain; its initial blue quota is not established independently of same-wave collections. The local second quota remains twenty provisionally. This is an explicit remaining reference gap, not a certified source-game value.

The observed first swap `(4,10) -> (5,10)` now leaves 34 moves and 25 crates, matching the reference's crate counter. The local Sun counter is fourteen, compared with twelve in the source frame. Later charging, refills, power births and exact difficulty remain unverified. The local ten-action diagnostic clear leaves 25 moves; the recorded reference uses 26 accepted actions and leaves nine. Neither assisted route is a human difficulty certification.

## Model and presentation

- `M47/Data/Levels/C01_L015.json`: scoped `safeLockVersion: 1` and `crateMatchContactVersion: 1`, fixed two-layer crates, sealed-segment refill and contact-timed floor transport version 2. Refill seed 36015 is retained; no new speculative seed was promoted.
- `M46/Runtime/BoardModel.cs`: this Level 15 version allows different matched neighbor cells to damage the same crate separately. A single power activation still damages each crate once. Consecutive layer reactions are separated by 0.16 seconds so the intermediate stage remains visible.
- `M48/Runtime/AdvancedObstacleRulesPure.cs` and `SafeCoinRules280.cs`: durable Sun/Water lock phases, wrong-color/direct-hit rejection, a single protected twenty-coin reveal, two four-section upright cores and a full seven-section horizontal core. There are fifteen core sections but only three whole-emerald goals. Existing color-lock rules are retained for older definitions.
- `M47/Runtime/SafePresentation416.cs` and `SafeLockHUD416.cs`: reuse the approved wood/teal/gold safe, with one live Sun/Water marker at the exact seven-by-five center. Corners, hinges and handles retain their texel scale; extra width is confined to plain spans. Doors fold aside in 2D. No new bitmap or replacement asset GUID is introduced.
- `M47/Runtime/EmeraldColumnVisual417.cs`, `M46/Runtime/EmeraldColumns417.cs`, `BoardPresentation.cs` and `M48/Runtime/AdvancedObstaclePresentationPure.cs`: allocate the three future payload meshes without adding model pieces, then use the approved continuous green cores, grinders and falling chips after the reveal. The objective order is emerald, coin, crate, floor.
- `M47/Runtime/GameplayScreen.cs`: binds the scoped safe/payload presentation and suppresses the old raw safe body when the replacement is active, preventing duplicate panels.
- `App/PreLevel/Runtime/ObstacleIntroductionRules.cs`: a localized seven-second first-encounter explanation covers both colors, separate coin collection, three cores, layered crates and floor. Both selection overloads include the card.
- `Resources/HOTR_LegacyLevels422/C01_L015.json` and `App/Profile/Runtime/VersionedLevel117.cs`: retain and resolve the exact prior definition for saved attempts. It keeps its red/green locks, falling single-layer crates and five-section reveal bar. New flags do not silently change an old saved board.

## Verification and delivery

Native Unity 2022.3.62f3 currently passes 1,340 assertions, three real GPU payload probes, an ordinary full clear and all per-action checkpoint restores. A compiled route samples the complete door opening across 34 native frames. Regressions pass: Level 14 2,260 checks, Level 10 829, historical definitions 765 and obstacle introductions 755. The Level 10 presentation eligibility assertion now permits the explicitly versioned Level 15 extension; its original model checks remain intact.

Preflight A cleared on the realme, but only two opening frames were sampled. Preflight B tightened that gate and failed the short capture despite reaching all objectives. A subsequent instrumented run identified screenshot stalls: frames jumped by about 0.23 seconds when capture requests were submitted. The final capture-free Android touch run samples the complete opening across 34 frames, from age 0.00012 to 0.54960 seconds, with roughly 0.0167-second frame deltas. This isolates the short-capture artifact from normal gameplay. The runtime sampler also now clamps trimmed anticipation to its actual track start; a separate native regression exercises that edge case. Final C passes the capture run across 3,909 sampled phone frames, with eight door frames under screenshot overhead, all four objectives cleared in ten checked actions, 25 moves left and a successful retry. A separate ten-gesture Android OS run also clears all objectives, leaves 25 moves and records the full 34-frame door opening without in-animation captures. Both runs report zero managed errors/exceptions, forbidden tile draws, stale artwork, HUD/lock mismatches, marker-bound violations or emerald mesh mismatches. The automatic test additionally verifies exactly one reveal, twenty separately collected coins, three whole cores / fifteen sections, 27 reinforcement stages and unchanged tool stock.

All workspaces, caches, logs and APKs are on E:. Source remains Unity 2022.3.62f3; Android uses the existing qualified Unity 6000.3.27f1 clone. The separate QA package is `com.heartoftherain.review422`, labeled **Golden Heart - Level 15 Test**. This review does not publish a release, change the production profile or hosted catalog, or certify billing/advertising.


## Final artifact and owner state

- APK: `E:\HOTR_BuildTemp\Review422\GoldenHeart_GameplayReview422C.apk`.
- Separate package: `com.heartoftherain.review422`; label **Golden Heart - Level 15 Test**; QA version `0.9.170-review422`, code 1, signed with the isolated E: test keystore. This is not a RuStore production submission.
- SHA-256: `c9be8461bbc7a16c95fd4ecc8277a1d00c7a19530fcfac63fca4dfdc9de77580`; the installed APK hash matches exactly. Build reports zero errors and warnings.
- The phone is restored to a fresh manual Level 15 opening: 35 moves, 3/20/27/84 objectives, twenty-Sun lock, zero accepted actions, no automatic moves or testing timeout. The reset helper now rejects existing manual progress and clears its own stale report before relaunching.
- Approved Level 14 QA package `com.heartoftherain.review421` was uninstalled. The main `com.heartoftherain.game` app remains installed; its data was not touched. No Level 16 work or hosted rollout was performed.

Evidence: `Verification/Evidence/GoldenHeart/Review422/Comparison.html`, `Findings.json`, `NativeChecks.json`, `DoorTimeline.json`, `Phone/DeviceChecks.json`, `Phone/ManualTouchChecks.json`, `Phone/ManualTouchReport.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json`. Stop at Level 15 for owner findings review. Remaining exact-reference quota/refill/difficulty differences are described above.