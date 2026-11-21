# Review 262 — Violet refill trace and candidate seed

Review 263 supersedes the provisional seed selection below: the current isolated candidate uses seed 802403 and matches four observed move/goal counters. This file retains Review 262's seed-5202 trace as historical evidence. See `263_VIOLET_SECOND_REFILL_AND_FOUR_TURN_CANDIDATE.md`.

10 November 2026

## Finding

The retained Match Villains Level 7 attempt has 16 accepted actions. Its first three goal displays are 63→60→57→56 at 30→29→28→27 moves; later reviewed checkpoints include 23/28 after action seven and 18/16 after action twelve. The attempt wins on action sixteen with 14 moves left. These are observed outcomes, not a specification for the reference game's random generator.

Review 261's candidate used an arbitrary refill seed. That seed matched the first two goal totals but generated different gems after action one. By action three it had 51 flowers left, and its fourth recorded swipe produced no match.

## Change

- Kept the original 9×10 opening, one-cell Violet Bell artwork and isolated candidate status.
- Changed only `C01_L007_VioletCandidate_R1.json`'s provisional `tileSeed` from 261 to **5202**. This seed matches every visible gem in the four lower rows of the settled reference frame after action one, as well as the 57-flower display after action two.
- Added `VioletReferenceTrace262Verification` to replay all 16 recorded input coordinates against the candidate and report the first divergence. The code does not alter the live level or shared refill rules.

The first three candidate displays with seed 5202 are 29/60, 28/57 and **27/46**. The reference's third display is **27/56**; the candidate rejects the recorded fourth swipe. The observed difference follows the second refill/cascade. A sweep of 16,384 seeds found four that reproduced the full first settled lower-board state; only seed 5202 among those four also reached 57 after action two. None of the first 256 tested seeds matched the action-seven goal checkpoint. This search does not prove no matching seed or exact hidden-rule mismatch exists.

## Verification

- [Trace report](../../Verification/Evidence/Review262/VioletReferenceTrace_Checks.json): first settled board exact, second goal exact, third goal differs; 16,384-seed bounded diagnostic recorded.
- [Candidate model report](../../Verification/Evidence/Review262/VioletCandidate_Checks.json) and [actual GameplayScreen Play Mode report](../../Verification/Evidence/Review262/VioletGameplay_Checks.json): both pass the first move at 29/60, the goal icon remains bound, and returning to live Level 7 clears the candidate. Opening and first-turn screen captures at 360×640 and 390×844 are in `Verification/Evidence/Review262/`.
- [Playability report](../../Verification/Evidence/Review262/VioletPaths_Checks.json): 10/10 bounded model paths win without faults or empty settled cells; random choices require 16, 20, 30 and 30 actions, and objective-seeking choices require 6–9. All wins replay to identical settled states. This is reachability, not human difficulty or reference parity.
- [Native baseline](../../Verification/Evidence/Review262/Native_Checks.json): 535 passed, zero failed; the Unity log has no C# compile warnings/errors.

The candidate is **not** active Level 7, a signed Android build, a physical-device result or a hosted catalog change. We have no basis to alter the shared matcher, power rules or Violet durability to force the third count. The next evidence needed is a cell-by-cell second-refill comparison and a device playtest after the candidate's mechanics are selected.
