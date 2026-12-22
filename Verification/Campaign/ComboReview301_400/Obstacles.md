# Obstacle and power-up testing, levels 301–400

All 300 saved attempts cleared their goals in the Unity 2022.3.62f3 board model. They included 4,537 player inputs and 1,059 swaps between adjacent powers. On those winning routes, every one of the 30 obstacle and floor groups had a recorded interaction during a combination turn. The Mill Cart rolled in its own resolution step. The other 29 groups also registered events during the initial combined power. These runs found no new obstacle-rule defect. [Per-family mechanics and encounters](ObstacleFamilies.csv) · [Winning player-input routes](WinningCombos.md)

## What matched the source

The original action ledger contains 871 recorded power combinations across all 100 levels. The 1,573 distinct before-and-after screenshots matched their recorded SHA-256 hashes. After mapping the original HUD names to the game's goal counters, the recordings showed **345 distinct pair and obstacle-goal combinations** that lowered a counter or completed a goal. Unity reproduced all 345. Natural winning routes accounted for 274. Placing two powers on eligible adjacent tiles reproduced a further 69. The last two required targeted placements on the corresponding original levels. [Original action ledger](../../Evidence/MatchVillains237/Derived/Campaign301_400/PowerRecipes/CombinationOutcomes301_400.csv) · [Each original outcome and its Unity witness](PairGoalOutcomes.csv)

| Targeted combination | Result in Unity |
| --- | --- |
| Level 335, Rocket + Rain Seeker | On turn 16, swapping the powers at (6,4) and (6,5) delivered the final Watch Lantern, reducing the goal from one to zero. Both Rocket orientations produced the delivery. |
| Level 350, Rain Seeker + Bomb | On turn 10, swapping the powers at (2,2) and (3,2) reduced the Laser goal from two to one. |

Coordinates use the game's zero-based board grid. The reference screenshots span a complete turn, including cascades and refill. A matched outcome establishes that the same pair can advance the same goal. Exact hit counts depend on the opening, intervening moves and board state. Each row gives the original screenshot paths and an actual Unity seed and turn. [Witnesses and screenshots](PairGoalOutcomes.csv)

The current 100 level definitions match the hashes of the existing native opening comparisons. Those comparisons cover 4,160 playable cells and 2,936 visible obstacle and layer positions on levels 301–350, then 4,165 playable cells, 3,032 visible obstacle cells and ten exposed layer cells on 351–400. Source footage leaves some concealed key assignments, refill-column allocations and ties between eligible Storm Bell targets unresolved. [Chapter 7 comparisons](../Chapter7/README.md) · [Chapter 8 comparisons and source limitations](../Chapter8/ObstacleStudy.md)

## Mechanics and feedback

The controlled sweep used 21 pairings on each board at the opening, one-third and two-thirds of its standard winning route. That gives 6,300 swaps covering all 15 named pair types, including both Rocket orientations. Checks covered the actual combination consumed, move cost, permitted goal counts, emission timing, protected floor coverage and checkpoint restoration. The five Golden Seekers from a double-Golden swap were checked against the number that received valid flight targets. Replaying all 4,537 natural inputs and 6,300 placements produced 10,837 matching checkpoint round-trips. The three targeted swaps passed the same checks. [Native results, fingerprints, pair locations and event counts](ObstacleInteractions.zip)

The focused regressions also exercised crown removal and exposed-body collection, repeated hits on a shared Storm Bell, chain reactions, immunity to ordinary matches, complete key exposure before dial delivery, capsule gravity in both orientations, Volt and pod emissions, the two stages of Briar Plates, and independent vault quotas and chamber contents on levels 360 and 370. On level 363, moves 15 and 23 each preserved both Syrup cells from the cart breaking the jar, with matching floor events, goal credit and restored state. [Native test source](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ComboObstacleAudit301To400.cs) · [Per-family rules and observations](ObstacleFamilies.csv)

Visual review used the existing GameplayScreen recordings. The Storm Bell's dark housing breaks into separate corners around the rising bell before the electric cross fires. The Pumpkin splits into curved rind and stem pieces. The Rain Coil sends pink Volts visibly across intervening cells. The Reservoir sends two-cell capsules outward, and the Blossom Reel lays Petals progressively along its lane. The twelve standard and reduced-motion clip files matched the motion capture manifest. The six standard clips were inspected frame by frame at selected times. [GameplayScreen motion gallery](../Chapter8/Motion/Gallery.html) · [Original Bell discharge](../../Evidence/MatchVillains237/Derived/Mjolnir351/ElectricalDischarge.jpg) · [Original fish stages](../../Evidence/MatchVillains237/Setup/FishCases356/ReviewedFish.jpg)

## Reproduce

Run the following from the project root with the canonical Unity editor closed. Results are written to the E: workspace. The publisher checks the footage hashes, level definitions, motion manifests and native test receipts before producing the CSV files and evidence archive.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/ComboReview301_400/run_obstacles.ps1
python3.14 -B Verification/Campaign/ComboReview301_400/publish_obstacles.py
```
