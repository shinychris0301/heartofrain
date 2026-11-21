# Review 320 — Level 15 Safe coin-count foundation

12 November 2026. The retained Match Villains Level 15 opening reports a 20-coin goal inside an opaque 7×5 lower region. The current HOTR Level 10 Safe is a 5×5 actor that always reveals 25 coins. Level 15's enclosure size, Emerald reveal timing, syrup coverage and complete playability still require separate implementation and visual review. This change supplies only a configurable coin payout for the existing 5×5 Safe; it does not claim a Level 15 match or alter any active level JSON.

`ObstacleCell.safeCoinCount` is opt-in. A missing/zero value preserves the original 25-coin Level 10 behavior and its saved checkpoints; values 1–25 are accepted for a future authored Safe. The value is carried by the Safe's board pieces, checked against the authored level during checkpoint restoration, and determines the goal units and reveal count. A 20-coin Safe reveals the bottom four rows of its footprint and leaves the fifth row to refill. The newly revealed coins retain the existing same-wave protection.

## Native checks

- [20-coin check](../../Verification/Evidence/Review320/SafeCoinCount.json): Unity 2022 model opens the opt-in Safe in five accepted actions, creates exactly 20 coins, preserves all 20 through the opening wave and after checkpoint restore, rejects an over-capacity count and a forged checkpoint payout.
- [Level 10 regression](../../Verification/Evidence/Review320/Level10Regression.json): the unmodified Level 10 still reveals 25 coins and wins in ten accepted actions with 18 moves remaining.
- [Campaign check](../../Verification/Evidence/Review320/CampaignRegression.json): all 50 active openings and retained replay paths pass.
- [Versioned save check](../../Verification/Evidence/Review320/VersionedLevels117.json): 562 checks pass across 50 levels.

These are native Editor model checks. No new APK, Android rendering check, hosted worker update or Level 15 replacement was made. The next design step is a reviewable Level 15 candidate that respects the reference's 9×11/89-cell mask, 35 moves, 27 crates, three Emerald actors, 20 coins and 84 syrup cells while defining how the 7×5 enclosure reveals its contents. The reference footage does not establish every hidden hit/refill rule; unobserved behavior must be labeled as a local proposal.
