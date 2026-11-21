# Review 263 — Violet second refill and four-turn candidate

10 November 2026

## Cause of the third-turn gap

Center-pixel sampling of the retained 900×1600 Level 7 captures confirms that seed 5202 matched every visible gem after the first move. After the second move, eight cells differed from the reference, **all within columns 0–2**. Both boards still showed 28 moves and 57 flowers. The recorded third swipe occurs at columns 6–7.

A native Unity model counterfactual replaced only those eight gem colors on a copy of the settled candidate board. The unmodified copy's third turn went from 57 to 46 flowers. The corrected copy went from 57 to 51. In both copies, the first match phase removed exactly **one** flower, matching the reference's final 56-flower count for that turn. The extra candidate removals occurred in later gravity/match cascade phases. This supports a refill/cascade difference for this observed turn; it does not prove complete Violet-rule parity.

See [sampled cell comparison](../../Verification/Evidence/Review263/VioletSecondRefill_SourceComparison.json) and [phase-level counterfactual](../../Verification/Evidence/Review263/VioletSecondRefill_Counterfactual.json). The counterfactual retains historical seed 5202 for reproducibility. The sampling tool is `Verification/Tools/MatchAdaptation263/ReadVioletLowerRows.ps1`.

## Candidate improvement

A bounded diagnostic prefiltered one million xorshift seeds for the exact first refill, then tested 244 matching seeds in the native Unity model. Of those, 162 matched the second goal count; 64 matched the third count; 13 accepted the fourth recorded action. Two also reached the fourth reference count of 53 flowers. Seed **802403** had fewer third/fourth frame differences than the other count-matching seed, so the isolated `C01_L007_VioletCandidate_R1.json` now uses it.

The current candidate reproduces the recorded opening, the entire visible lower board after turn one, and the move/goal counters through turn four: **29/60 → 28/57 → 27/56 → 26/53**. Its second frame still differs in six gem cells, all in columns 0–2. The recorded fifth swipe is rejected as “No match” on our board. Do not interpret matching counters as complete board or rule parity. See [seed sweep](../../Verification/Evidence/Review263/VioletSeedSweep_Checks.json), [current cell comparison](../../Verification/Evidence/Review263/VioletSecondRefill_CurrentComparison.json) and [recorded-action trace](../../Verification/Evidence/Review263/VioletReferenceTrace_Checks.json).

## Verification and scope

- [Candidate model](../../Verification/Evidence/Review263/VioletCandidate_Checks.json) and [actual GameplayScreen Play Mode](../../Verification/Evidence/Review263/VioletGameplay_Checks.json) pass the first turn and the Violet objective binding; screen captures at 360×640 and 390×844 are in `Verification/Evidence/Review263/`.
- [Bounded playability](../../Verification/Evidence/Review263/VioletPaths_Checks.json): 10/10 winning paths, zero model faults or empty settled cells. Random-choice paths took 11–26 moves; objective-seeking paths took 8–9. These are automated paths, not a human difficulty measure.
- [Native baseline](../../Verification/Evidence/Review263/Native_Checks.json): 535 passed, zero failed, no C# compile warnings/errors.

Only the isolated candidate seed and verification tooling changed. Live Level 7, the shared match/refill/power rules, Android APK and hosted catalog remain unchanged. Full reference parity, human balance and device rendering still need evidence before activation.
