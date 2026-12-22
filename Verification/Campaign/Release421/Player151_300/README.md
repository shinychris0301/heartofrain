# Player and obstacle verification for levels 151–300

The release candidate reached a visible result on all 150 levels through Unity’s live GameplayScreen. The automated player submitted 3,313 accepted board gestures, won 18 attempts and exhausted its moves on 132. Every attempt settled once per accepted gesture and showed one terminal result. The opening, terminal board and result for each level are available at their native 720 × 1600 resolution. [Level gallery](Gallery.html) · [Per-level results](PerLevel.csv) · [Gesture receipts](Attempts.zip)

| Levels | Accepted gestures | Wins | Out of moves |
| --- | ---: | ---: | ---: |
| 151–200 | 1,125 | 8 | 42 |
| 201–250 | 1,072 | 4 | 46 |
| 251–300 | 1,116 | 6 | 44 |

The player chose actions from the visible settled board and submitted touch positions through the gameplay pointer handler. It used one repeatable Home-derived refill seed per level. The driver checked 3,463 opening or settled HUD states, 13,041 displayed objective counts and image bindings, and 312,708 active sprite/material instances. A separate native model replay matched the move count, remaining objectives and final board fingerprint for all 3,313 gestures. These results measure the tested strategy and seeds. Human difficulty was outside the scope of this run. [Player implementation](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerPass151To300.cs) · [Checks and fingerprints](Results.json)

Two additional player witnesses reproduced their recorded outcomes. Level 269 cleared in 25 moves. Level 282 reached its move limit on turn 24 after the Turtle stopped beside the firing Orb on turn 13. The live screen showed the ordinary win and loss results. [Level 269 result](Screens/Witness269-Result.webp) · [Level 282 interaction](Screens/Witness282-Merge.webp)

## Obstacle mechanics and artwork

The Unity fixtures passed for Frost Trellis, Blossom Reel and Watch Lantern in Chapter 4 and for Snap Bloom, Briar Plate, Spring Reservoir and River Fish in Chapter 5. The reservoir regression followed 21 levels through 310 turns and checkpoint restores. It recorded 76 opened reservoirs, 152 opened capsules and 304 fish collections. The goal display on levels 249 and 250 matched the arrival clock on all 13,547 samples. [Native checks](ObstacleChecks.log) · [Goal flight counts](GoalFlights.json)

The Chapter 6 fixtures verified three layers per Linen Sprout, one credit on release, intact falls, vault and foliage reveals, finite inlet supply, diagonal movement between touching cabinets and a reel that crosses a gap. Twelve additional frames from the live GameplayScreen show the approved Golden Heart sprite on all three stages, its band peeling, its release and the delayed reel contacts. On level 264 the recorded opening match struck five sprouts while a sixth fell intact. On level 291 the first lane supplied five sprouts before two reel strikes. [Wrapped sprout](Effects/Sprout-3.webp) · [Final release](Effects/Sprout-Unwrap-1.webp) · [Level 264 contact](Effects/L264-Adjacent.webp) · [Level 291 refill](Effects/L291-FirstRefill.webp) · [Reel strike](Effects/L291-ReelContact.webp)

Level 261 preserved the recorded ordering of the Orb–Rocket merge and lane refill. The reference freed eight sprouts on that move. Golden Heart freed nine, five and four on the standard and two retry seeds with the same swipe direction. Refill colors and the directions of individual Rockets can differ. The two retries formed the second Orb seen in the recording. [New second-Orb frame](Effects/L261-SecondOrb.webp) · [Recorded comparison and coordinates](../../PlayerPass151_300/Obstacles261/README.md)

## Reference coverage

The Chapter 5 and Chapter 6 audits matched all 100 recorded openings against the current definitions, covering 4,162 and 4,288 playable cells respectively. The Chapter 6 evidence check also verified 162 distinct images, ten recordings and the five closed/open panel pairs. Authoring recovered 1,260 visible ordinary tile colors. Golden Heart supplies the colors at 89 obscured positions. [Chapter 5 reference audit](../../Chapter5/ReferenceAudit.json) · [Chapter 6 reference audit](../../Chapter6/ReferenceAudit.json) · [Release evidence and image hashes](Evidence.json)

All 50 Chapter 4 definitions still match their approved hashes. At the recorded source paths, 25 of the original layout ledgers, 30 opening images and 14 of 53 supporting image or footage references remain available. Every available file matched its expected hash. The earlier complete audit remains the basis for the remaining comparisons after the owner retired the early archive. [Historical audit](../../Chapter4/ReferenceAudit.json) · [Archive retirement record](../../../Evidence/MatchVillains237/Maintenance/DeleteLevels001_200_20261207/README.md)

The three isolated graphical workers used Unity 2022.3.62f3 and project inputs checked against 10,053 canonical assets, package and settings files. The gallery covers 450 per-level opening, terminal and result frames, three normal-speed first-action frames and seven witness frames. The release checker verified the gesture receipts, native image dimensions and image hashes. A pixel scan found zero 5 × 5 patches of Unity’s missing-material color. [Evidence publisher](publish.py) · [GameplayScreen runner](../../PlayerPass151_300/Gameplay/run.ps1)
