# Review 256 — Level 4 reference opening candidate

9 November 2026. A separate [floor candidate](../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L004_FloorCandidate_R1.json) now records the observed Match Villains Level 4 opening. It is **not** connected to the shipped level bank. The active Heart of the Rain Level 4 remains its existing 73-cell moss level; no APK, hosted catalog or production configuration changed.

## Source and authored opening

The [retained native opening capture](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T092048_854316900_BS_L004_A01_Syrup_Tutorial_before.png) shows 9 columns, 9 rows, the four outer corners excluded, 30 moves, one covered center cell and 76 uncovered cells. Its four visible gem families were mapped into the existing Heart of the Rain tiles: green→leaf, red→heart, yellow→sun and blue→water. The candidate supplies nine top refill sources. Of 77 cell colors, 75 were sampled visibly; the tutorial hand obscures two, inferred from the visible covered seed and forced first match. These confidence notes and the top-down color rows are stored in the candidate JSON.

The candidate has localized floor lesson strings for English, Spanish, French, German and Russian. The existing `GameLocale.T` path supplies those strings when the candidate is loaded for a preview. The original story and current live level are unchanged.

## Verified behavior and exact gap

The [native candidate report](../../Verification/Evidence/Review256/Level4Candidate_Checks.json) validates all 77 cells, the four-color map, full refill, legal moves, five lesson locales and a version-2 save/restart roundtrip. A first audit mapped the fourth and fifth recorded swipes to the wrong board coordinates. The corrected replay converts the native 900-pixel capture using cell centers `x=90+90*column`, `y=508+90*topDownRow`. The candidate now uses refill seed 759, which reproduces the first five move/goal totals:

| Action | Reference | Candidate |
| --- | --- | --- |
| Opening | 30 moves / 76 uncovered | 30 / 76 |
| Guided green swap | 29 / 73 | 29 / 73 |
| Yellow four-match | 28 / 69; vertical rocket | 28 / 69; vertical rocket |
| Covered rocket tap | 27 / 60 | 27 / 60 |
| Upper swipe, native `(270,598)→(360,598)` | 26 / 56; bomb at column 4, row 3 | 26 / 56; no bomb at that cell |
| Middle swipe, native `(180,958)→(270,958)` | 25 / 50; horizontal rocket at column 2, row 7 | 25 / 50; horizontal rocket in that cell, but earlier bomb absent |
| Next rocket tap, native `(180,1048)` | 24 / 40 | 24 / 41 |

The corrected sweep tested 4,096 refill seeds. Ten matched the first four totals; only seed 759 also matched the fifth total. Two other seeds produced a bomb at the reference cell after action four, but both missed the fifth total (25 / 52). No seed matched the first six totals; seed 759 reached 24 / 41 rather than 24 / 40. These are **refill and power-creation gaps**. Matching totals alone does not establish board parity. No global power rule was changed on this evidence.

The [actual GameplayScreen Play Mode check](../../Verification/Evidence/Review256/FloorGameplay_Checks.json) loaded this candidate through an isolated override, verified one then four rendered covered cells, the floor icon and displayed objective count, and cleared the floor visuals on reload to the live moss level. Its [opening](../../Verification/Evidence/Review256/FloorGameplay_Opening_390x844.png) and [after-first-turn](../../Verification/Evidence/Review256/FloorGameplay_AfterGuidedTurn_390x844.png) captures show the candidate board renderer without the overlay HUD. The [native baseline](../../Verification/Evidence/Review256/Native_Checks.json) passed 535 checks with zero failures.

## Next gate

The [Review 257 trace](257_LEVEL4_REFILL_AND_POWER_TRACE.md) narrows the missing bomb to a refill/cascade difference while confirming the fifth rocket placement. Verify the complete eight-action sequence, bounded player playability, tutorial UI and Android behavior before replacing the live level. Preserve the old level hash and run the Review 247 history gate before any hosted catalog cutover. Five matching totals do not establish full reference parity or a release-ready level.
