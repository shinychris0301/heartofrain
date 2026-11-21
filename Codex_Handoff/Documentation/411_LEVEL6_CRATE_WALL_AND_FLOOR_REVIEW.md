# Level 6: crate wall, covered vacancies and phone test

16 November 2026. The owner approved Level 5 and requested the next level plus a phone test APK. This review covers Level 6 only. Level 7 is not started.

The reference opening and current campaign share nine columns, ten rows, 90 active cells, 36 moves, 36 two-stage anchored crates, 72 uncovered targets and 18 empty covered cells in the lower two rows. The reference's first swipe is (1,6) to (1,7), using bottom-left coordinates. The old authored colors made it match away from the crate wall: no reinforcement was removed and no rocket appeared at the expected cell. This was a concrete opening discrepancy, rather than an inferred hidden-rule issue.

Twenty-seven of the 36 upper tile colors now match the directly inspected reference positions. Project artwork and approved tile identities remain Leaf 1, Heart 2, Sun 4 and Water Drop 5. Rows y=9 down to y=6 are `RYBRBRBBY`, `YGRGYBGRG`, `BGYBYGYRY`, `GYGGBRRGR`, with R=Heart, Y=Sun, B=Drop and G=Leaf. The transcription and its source image hash are recorded in the evidence.

Level 6 also opts into the approved contact-timed floor transport with `floorTransportVersion: 1`. No global rule or obstacle art was changed. Geometry, 36-move budget, goals, crate positions/HP, anchored behavior, spawn points and initial floor remain equal to the predecessor. The exact former JSON is retained at `Resources/HOTR_LegacyLevels411/C01_L006.json`, SHA-256 `006FB9E64CE986FC4BE29B2B395AB2DB50635D31AB2C64D3558A176DEAB6E512`. `VersionedLevel117.FloorPredecessor409` resolves it for older saved attempts, preserving their source-only floor rule and old opening colors.

The corrected first swipe produces the vertical rocket at (1,6), damages exactly four upper crates and leaves 35 moves / 36 crates / 72 floor targets. All 18 lower cells remain empty and no crate falls. The first rocket tap then leaves 34 / 35 / 72 with six partly damaged crates and the lower rows still empty. These counters and visible stages agree with the retained reference screenshots. Lower rows fill only when a route opens through the crate bank.

Verification:

- Native Unity 2022 passes 1,769 phase/model/checkpoint checks: opening, first reinforcement loss, crate anchoring, covered vacancies, rocket damage/removal, lower refill, floor monotonicity, exact checkpoints and legacy rule binding.
- The early synthetic first-hit assertion incorrectly included later cascades. Final tests isolate the first power phase and use a separate one-HP column fixture for final-hit/refill checks. The rejected pre-alignment and fixture reports remain separate from final acceptance.
- Saved-definition regression passes 765 editor model/profile checks across all 50 bindings. This is not fifty Android playthroughs.
- Four bounded objective-seeking runs on default seed 268 converge on the same ten-action clear with 26 moves remaining; replay checks pass. This is not four unique human playthroughs or difficulty certification.
- Physical realme and LDPlayer both pass a real Android first swipe and rocket tap. After an explicit reset, the native-checked ten-handler-action route plays at normal playback speed and clears both goals. All 90 cells are occupied and covered at the end. This is not ten OS gestures or a natural Home/reward-settlement test.
- All per-action move/crate/floor/HP/lower-occupancy counters match across devices. Both observe exactly 36 reinforcement losses, 36 crate removals, both crate bodies, separate strap and wood debris, lower refill and zero crate-motion observations. Realme samples 2,871 frames; LDPlayer samples 2,841. Both report zero managed errors/exceptions, forbidden regular tiles, out-of-mask floor observations or floor/HUD mismatch frames. Screenshot encoding is included; this is not a performance benchmark.

Final APK: `E:\HOTR_BuildTemp\Review411\GoldenHeart_GameplayReview411A.apk`. Package `com.heartoftherain.review411`, launcher name **Golden Heart - Level 6 Test**, version `0.9.170-review411` / code 1. SHA-256 `bf3e6cb55d9fd267836475e52084422d28338414d604498fed5c9b6a44d2d233`. Build errors/warnings: zero. This is a separately signed development test, not a RuStore release. The build wrapper restores its clone's original production guards/settings; runtime/data input hashes match the source.

The test remains installed on realme in manual mode at the opening, with a restart control and no automatic moves/timeouts. The approved Level 5 phone probe and completed Level 6 emulator probe are removed. Main package `com.heartoftherain.game` remains `0.9.170` / code 337 with its profile untouched.

Remaining reference differences: the first five recorded reference actions are accepted, but the sixth recorded power tap is absent after different refills/power births. Crate band orientation and material remain visually different; the approved project art is retained. The reference locks the four tools, while this isolated stocked-tools preview does not validate production FTUE inventory gating. The reference's 24-action completion and this expert ten-action route do not establish matching human difficulty. No complete hidden-RNG or reference parity claim is made.

No hosted catalog, replay worker or main release was published. The changed client definition and compatible replay worker require qualification together before a production cutover. FirstStart and other app-wide gaps remain separate.

[Comparison and screenshots](../../Verification/Evidence/GoldenHeart/Review411/Comparison.html), [findings](../../Verification/Evidence/GoldenHeart/Review411/Findings.json), [native checks](../../Verification/Evidence/GoldenHeart/Review411/NativeChecks.json), [phone](../../Verification/Evidence/GoldenHeart/Review411/Phone/DeviceChecks.json), [platform counters](../../Verification/Evidence/GoldenHeart/Review411/PlatformComparison.json), [scoped definition diff](../../Verification/Evidence/GoldenHeart/Review411/DefinitionDiff.json).
