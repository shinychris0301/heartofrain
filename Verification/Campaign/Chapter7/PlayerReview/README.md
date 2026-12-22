# Chapter 7 player-perspective review

This review covers levels 301–350. A goal-aware automated player selects ordinary swipes, power taps and combinations from the current board. On Android, the inputs go through the app's touchscreen handler after entering through Home and the level preview. Each level has an independent disposable profile starting one level before it. The two introductions ran at normal speed and the other Android attempts accelerated animation playback between touch inputs. Move-limit losses declined the continuation offer and debited one life. These attempts measure the first no-inventory attempt for this strategy. [Per-level results](Difficulty.md) · [Download the results as CSV](Difficulty.csv)

One LDPlayer guest in slot 1 ran all 50 attempts. The player made 1,047 accepted inputs, cleared 8 levels, and reached the move limit on 42. Each attempt settled with its expected progress, reward or life debit. Level 330's attempt opened the outer vaults and collected all three concealed Rose Jewels. Every level has an Android opening, result and input record. The guest was shut down after the corrected tutorial retest. [Android attempt evidence](AndroidAttempts.zip) · [Totals and build hash](Results.json)

## Difficulty

Unity 2022.3.62f3 ran 30 fresh-seed board-model attempts per level using three decision styles and the same seed derivation as a local Home launch. The player considers visible goals, match shapes and available powers, with no lookahead or saved solutions. It won 237 of 1,500 attempts. Eleven levels received another 120 trials each. The extra sample produced 24 wins, with at least one win on 45 levels across both samples. All 2,820 attempts ended with a win or at the move limit. [Native attempt records](FreshSeedAttempts.zip)

Levels **309, 311, 331, 332 and 348** had zero clears in 150 forward attempts each. The most persistent bottlenecks were Guardians and Pumpkins on 309, Syrup coverage and Linen Sprouts on 311, Sculptures and Snap Blooms on 331, Swords and Guardians on 332, and Volt and Linen Sprouts on 348. Levels 301 and 305 cleared all 30 initial trials. The earlier Unity winning routes include every stage within its authored move allowance. [Winning routes](../WinningReplays.zip)

The per-level labels use the fraction of wins in the Unity sample. Consistent clear means at least two thirds. Variable means one third to fewer than two thirds. Tight means 10% to fewer than one third. Very tight means a win rate below 10% with at least one win. No sampled clear means zero wins. The reference column uses the recorded winning attempt and moves used. The reference controller could start with powers that the unboosted Golden Heart board does not receive. These trial rates characterize the strategies tested. Human completion rates remain unmeasured. [Reference playthrough index](../../../Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.csv)

## Tutorials and obstacle checks

- Level 301's introduction explains the two Guardian stages. A power hit knocks the crown off and a later adjacent match or direct strike collects the exposed Guardian. The appearance uses Golden Heart carved wood and bronze. [Reference Guardian observation](../../../Evidence/MatchVillains237/Setup/LionKing301/README.md) · [Native effects](../Effects/README.md)
- The level 305 touch run reproduced the moves at 32 → 31 → 30, Soil at 70 → 67 → 65, and case dial at 12 → 12 → 11. The first swipe exposes part of the key and the second completes its release to the dial. An unrelated swipe left the tutorial and move count intact. [Reference guided swipes](../../../Evidence/MatchVillains237/Derived/L305_A1_ResumeCheckpoint/Observation.json)
- The original lesson card obscured the live dial on the Android display. The revised card leaves the dial clear and the spotlight keeps it bright. The two gesture cells still control the guided move. After installing the corrected QA build, the same LDPlayer guest showed both dial counts, ignored the unrelated swipe, reproduced the tutorial counters, and cleared the level in 6 of 32 moves. [Original Android lesson](Tutorial/Android-Before-Step1.webp) · [Corrected Android lesson](Tutorial/AndroidRetest/L305-Guide1.webp) · [Corrected second swipe](Tutorial/AndroidRetest/L305-Guide2.webp) · [Android retest](Tutorial/AndroidRetest/L305.json) · [Corrected APK hash](Tutorial/AndroidRetest/Device.json) · [Unity capture](Tutorial/Native.json)
- The chapter has no authored free Hammer, Axe, Ram or Atlas lesson. Its first-visit instructional content is the Crowned Guardian card, the Rose Jewel Case card and the two guided Rain Key swipes. The four Rockets on level 331 are part of that board's opening. [Chapter mechanics and reference audit](../README.md)

After the tutorial fix, Unity verified the Guardian's power, match and fall rules, the Rain Keys' independent footprints and checkpoint restoration. All 150 stored winning routes passed again. The surface audit checked every opening mask, observed goal and move budget, and all 2,936 visible obstacle or exposed-layer positions. Golden Heart's painted Guardians, cases and keys have their own artwork. Some hidden Rain Key orientations and case assignments and the level 309 Guardian reserve split remain inferred where the recordings do not resolve them. [Opening comparison](../Gallery.html) · [Placement audit](../Review/ReferenceAudit.json) · [Concealed pieces and assignments](../reviewed_layers.json)

## Verification commands

Run these from the project root using Unity 2022.3.62f3. The tutorial capture includes both captions, tests their bounds against the dial, and verifies the counts after the second swipe.

```powershell
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Tutorial
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Verify
./.venv/Scripts/python -B Verification/Campaign/Chapter7/review_reference.py --native .verification-cache/Chapter7/Verify/Snapshots
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Routes -RetrySeeds
```
