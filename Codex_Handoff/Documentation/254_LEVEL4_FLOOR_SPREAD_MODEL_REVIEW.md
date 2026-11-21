# Review 254 — Level 4 floor-spread model

9 November 2026. The reference Level 4 recording shows a covered center cell, a forced downward swap into a three-gem match, and the goal moving from 76 to 73 with 29 moves left. A later covered-cell rocket visibly extends the floor along its lane. This change implements those observed model interactions on **optional floor levels only**. The active Level 4 asset is still the existing moss level; no APK, hosted catalog or production service was changed.

## Model behavior

- A gem moved from a covered cell carries coverage into the match formed by that swap. Coverage remains on the original floor cell. A match already on covered floor also spreads to its matched cells. The remaining-cell goal decreases once per newly covered cell.
- A power launched from covered floor, or moved from it during the current swap, spreads coverage to active cells in its contact footprint. Normal uncovered powers do not receive this effect. Chain powers can use the floor created by an earlier power phase.
- Each match group decides whether it spreads against the floor state at the start of that resolution phase. This prevents one simultaneous group from propagating through another group in the same phase. Later cascades may spread from the newly covered floor.
- Accepted turns retain covered-cell positions in version 2 checkpoints; the final newly covered cell triggers the existing win settlement. Rejected swaps leave moves and coverage unchanged.

These rules are a **reference-informed implementation**, not proof of every hidden Match Villains rule. The recordings do not isolate all cascade, booster, obstacle, or power-combination cases. Further observed actions must be compared before activating the new Level 4 publicly.

## Verification

The [focused native Unity report](../../Verification/Evidence/Review254/SpreadNativeR3.json) uses a separate 77-cell, four-corner-excluded fixture with the observed center swap pattern. It settles at **29 moves / 73 uncovered cells**. It also checks an uncovered control match (no spread), a match on covered floor, a covered-cell rocket, save/restore after the turn, final-cell win, and confirms the active Level 4 asset remains moss. The fixture's other gem colors are synthetic; its matching total does not establish a full opening-board reproduction.

The [native baseline](../../Verification/Evidence/Review254/Native_Checks.json) passed **535 checks with zero failures**, including 50 current level openings and five winning campaign replays. No Android or physical-device evidence exists for the new floor mechanic because it is not rendered or enabled in the app.

The prior [floor checkpoint regression](../../Verification/Evidence/Review254/FloorRegressionNative.json) also passed after adding propagation: its six tampered-state rejections and 50-level campaign validation remain intact.

## Remaining activation work

Create a distinct floor layer beneath the gems, a floor objective icon and localized tutorial, then build a versioned Level 4 definition from the recorded 77-cell opening. Test the full reference action sequence, both screen sizes, save/restart, powers, and completion in an isolated Android build. Preserve old Level 4 assets and hashes for unfinished attempts. Use the Review 247 hosted-history gate before catalog or production rollout.
