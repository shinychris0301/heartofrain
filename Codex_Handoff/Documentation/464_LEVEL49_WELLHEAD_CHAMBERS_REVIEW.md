# Level 49 Wellhead Chambers

The reference uses a guided Orb pair to reveal the main board. The resulting position has 31 moves, 34 crates, 37 eggs and 87 floor targets. Golden Heart starts with those objectives on its original 96-cell board. The layered guided opening remains a separate design gap.

Eggs fall into open cells, respond to adjacent matches and power-up hits, and break into masked shell fragments. Reinforced crates stay anchored for both hits. New tiles enter from the board top, and purple coverage updates as each match or power-up effect reaches a cell. Two floor seeds are visible in the center lane, with seven more under the lower crate bank.

Unity passed 1,735 checks. The checked route used 14 of 31 moves without inventory boosters, with one temporary vacancy while a bay was sealed and all 96 cells filled at the end. The revised campaign replay stores that route. Saved-definition and Level 48 regression checks passed. The earlier fixed-egg board resolves by its archived hash. Player difficulty awaits manual playtesting.

All 50 board openings passed campaign validation, and the stored Level 49 route replayed to completion. The campaign suite still reports opening mismatches in the older replay fixtures for Levels 21, 28 and 36.

The realme passed the cutout tap, first swipe, falling-egg and shell effects, crate stages, floor spreading, 14-move clear and retry. The 3,961 audited frames showed zero runtime errors, bounds violations, HUD mismatches or terrain mismatches. The APK hash was verified on the phone and the app is open at the fresh manual Level 49 board.

## Board and obstacle comparison

The guided reference opening shows 32 moves, 85 crates and two Orbs. The guided move uses one move and removes 51 crates. The playable reference board below is the settled frame immediately after that move. It shows the 37 eggs and has two exposed floor seeds.

| Feature | Reference after the guide | Golden Heart opening |
| --- | --- | --- |
| Dimensions and active cells | 9 columns × 10 rows, 89 active cells | 9 columns × 11 rows, 96 active cells |
| Bottom cutouts | Column 5 | Columns 1, 5 and 9 |
| Ordinary tiles | 16 | 25 |
| Crates | 34, with inward steps starting on row 5 | 34, with repeated steps on rows 5–6, 7–8 and 9–10 |
| Eggs | 37, including center eggs in the top two rows and two full egg rows below | 37, with two clear top rows, a four-egg group and one full egg row |
| Initial floor coverage | Two vacant outer cells on the bottom row | Nine cells, including two visible center-lane seeds and seven under crates |
| Move budget and targets | 31 moves, 34 crates, 37 eggs, 87 uncovered floor cells | 31 moves, 34 crates, 37 eggs, 87 uncovered floor cells |
| Obstacle artwork | Bolted crate fronts and broad bands on the eggs | Diagonally braced crates and gold-filigree eggs |

Rows are numbered from the top. Each character represents one column from left to right. T is a regular tile, C a crate, E an egg, S an empty precovered floor cell and `-` a cutout.

| Row | Reference | Golden Heart |
| --- | --- | --- |
| 1 | `TTTTETTTT` | `TTTTTTTTT` |
| 2 | `TTTTETTTT` | `TTTTTTTTT` |
| 3 | `EEEEEEEEE` | `TTTEEEETT` |
| 4 | `EEEEEEEEE` | `EEEEEEEEE` |
| 5 | `CEEEEEEEC` | `CEEEEEEEC` |
| 6 | `CCEEEEECC` | `CEEEEEEEC` |
| 7 | `CCCEEECCC` | `CCEEEEECC` |
| 8 | `CCCCECCCC` | `CCEEEEECC` |
| 9 | `CCCCECCCC` | `CCCCTCCCC` |
| 10 | `SCCC-CCCS` | `CCCCTCCCC` |
| 11 | — | `-CCC-CCC-` |

With top rows aligned, 19 of the 90 slots in the first ten rows differ by occupant type or cell shape. Golden Heart also has an eleventh row. The openings offer different moves because their tile and obstacle positions differ. In the saved runs, the first ordinary move reduced the reference egg count from 37 to 32 and the Golden Heart egg count from 37 to 36. Those observations come from different swipes.

Later reference frames show a crate front losing reinforcement before the crate total drops, and 27 floor cells still to cover after the crate and egg goals finish. In Golden Heart the first new floor cell was captured with 33 crates and one egg still outstanding. These observations establish separate obstacle and floor goals. They leave move-by-move and difficulty equivalence unverified.

- [Reference board after the guide](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_96b23a8c-29b1-42c3-a759-2f3f8d5711af/Screens/20261111T010010_923260500_BS_L049_GuidedOrbOrb_after.png)
- [Golden Heart board on the phone](../../Verification/Evidence/GoldenHeart/Review464/Phone/ManualOpening.png)
- [Phone test results](../../Verification/Evidence/GoldenHeart/Review464/Phone/DeviceChecks.json)
- [Android test APK](E:/HOTR_BuildTemp/Review464/GoldenHeart_GameplayReview464.apk)
- [Unity Level 49 results](../../Verification/Evidence/GoldenHeart/Review464/NativeChecks.json)
- [Saved-definition results](../../Verification/Evidence/GoldenHeart/Review464/VersionedLevels117.json)
- [Campaign validation](../../Verification/Evidence/GoldenHeart/Review464/CampaignChecks.json)
