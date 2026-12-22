# Player difficulty for levels 451–500

[Results by stage](Difficulty.csv) · [Power-up pairs and progress](ComboTurns.csv) · [Attempt records](DifficultyTrials.zip) · [Totals and checksums](Summary.json)

**The first difficulty jump comes at 452.** All 180 attempts cleared the Hen introduction on 451. On 452, only 13 cleared. Pumpkins remained in all 167 losses, even though 140 of those attempts had collected every Golden Egg. The useful lesson is to keep a line attack for the right side when the nests open.

**Review 458, 461, 462, 463, 467, 468, 470, 471, 473, 481, 491, 494 first.** Neither strategy cleared these boards in the 180 sampled plays per board. Each has a separate verified solution. The ratings estimate where a player may need to change tactics. The results cannot establish human win rates.

| Stage | What makes the board demanding |
|---|---|
| [461–463](../Gallery.html#level461) | On 461 the median attempt still had all 62 Syrup cells to cover. Both 462 and 463 switch the task. On 462 all 180 losses left Swords and Soil. On 463 all 180 left Snow and 135 left the Turtle. The supplied player cleared 461 and 463 without a recorded loss. |
| [464](../Gallery.html#level464) | Five independent clears. All 175 losses left Volts. After five recorded losses, the reference player [spent 900 coins for a Continue](../../../Evidence/MatchVillains237/Derived/Campaign401_500/EarnedContinues/Grant02/Spend.json) with one Volt remaining and won in 27 moves, two beyond the original limit. The primary Golden Heart route finished in 20. |
| [468](../Gallery.html#level468) and [471](../Gallery.html#level471) | The supplied player lost five times on 468. In the 180 trials here 179 left Swords and 176 left Syrup unfinished. On 471 the median shortfall was 77 of 90 Volts. The primary route used all 19 moves. |
| [475](../Gallery.html#level475) and [485](../Gallery.html#level485) | The supplied player lost seven and ten times respectively. On 475 every loss here left Golden Eggs. On 485 all 174 losses left Locker Jewels, with a median shortfall of 52 of 60. These two levels are good candidates for further human playtesting. |
| [491](../Gallery.html#level491) | In 112 trials the player never found a power-up pair. The verified clear used six pairs. In 178 losses at least one Reel was still closed. A displayed Petal count of zero can hide the work yet to come. |
| [498](../Gallery.html#level498) | The pair-first player won three times. All 177 losses ended at the move limit with Snow remaining. The corrected lanes allowed ordinary play to finish in each trial. |
| [500](../Gallery.html#level500) | This is an 18-move reward round. All runs finished. The median haul was 575 coins with goal-first play and 541 with pair-first play. The full range was 361–777, before any first-clear award. |

## How to read the stage tables

**Goals / pairs** gives the wins out of 90 for each strategy on the same opening seeds. Both strategies combine power-ups. **Left unfinished** shows the two goals most frequently left outstanding and the number of losses containing each. One loss can leave several goals. **Ref. losses** comes from the supplied [recorded playthrough](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Pacing.json). The example moves and combinations come from the separate primary winning routes.

The 180 attempts determine the rating. **No sample clear** means zero wins, **Severe** means 1–8, **Very hard** 9–26, **Hard** 27–53, **Mixed** 54–116, and **Forgiving** 117–180. These are review thresholds. Level 500 is rated by coin yield separately.

[451–460](#levels-451460) · [461–470](#levels-461470) · [471–480](#levels-471480) · [481–490](#levels-481490) · [491–500](#levels-491500)

## What was measured

* **First attempts and retries.** For the 49 challenge levels, the first generated seed produced 6 goal-first clears and 2 pair-first clears. The other 89 seeds per level started from fresh boards. Across all 4,410 challenge seeds, goal-first play won 439 times and pair-first play won 382 times. The latter won 204 seeds the former lost, and lost 261 the former won. A pair is most useful when it reaches the current objective.
* **Independent inputs.** The [automated player](Player.cs) loaded the Unity-compiled game assembly under .NET 10. It chose from legal moves using exposed pieces, current goals and a one-move estimate of likely contacts. It masked pinned sheets, scored only occupied nests and varied its preference for creating powers or hitting goals. Pair-first play favors available pairs and nearby power creation. Both used the same deterministic attempt seeds and variation. No rewinds, solution files, starting boosters, inventory tools, extra moves or future refills were available to either strategy. The short planning horizon can miss setups a practiced player might see.
* **Game checks.** All 9,000 attempts ended in a win or a move-limit loss. The player validated move costs and board state after all 176,719 inputs and restored the checkpoint after each of 23,998 combinations across all 15 pair types. These runs include 84,911 Golden Eggs, 61,705 changes of nests, 31,169 Snow collections, 13,219 released pins and 25,104 new Syrup cells. No move limit or obstacle was adjusted as part of this test.
* **Solutions and reference.** A [separate replay](Witness.cs) reproduced the [50 original solutions](../WinningReplays.zip) in 724 moves with 175 power pairs. Each combination record covers the whole turn including cascades. Positive progress indicates a reduced target or additional reward coins. A negative Petal change means new Petals outnumbered collections. The supplied recordings show 66 board losses, 23 levels without prior losses and 247 power pairs on the winning attempts. The original playthrough differs in refill seeds, inventory and availability of Continues.
* These tests exercise the game model outside the Unity Editor. See the [rendered motion review](../Motion/Gallery.html) for visual evidence. The model tests do not measure touch response, tutorial presentation or device performance.

## Reproduce

From the repository root on E, use the compiled Unity 2022.3.62f3 game assembly and .NET 10. The player uses at most two workers and keeps temporary files under `.verification-cache/PlayerReview451_500`. The witness uses the same frozen assembly.

```powershell
$review = 'Verification/Campaign/Chapter10/PlayerReview'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2 -Witness
./.venv/Scripts/python -B "$review/publish.py"
```

## Levels 451–460

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [451](../Gallery.html#level451) | 30 | Forgiving | 90 / 90 | None | 0 | Move 3, Rainbow Orb + Bomb. Build a pair in the middle before the next change of nests. A single cascade collected 26 eggs from ten active hens. |
| [452](../Gallery.html#level452) | 21 | Very hard | 8 / 5 | Pumpkins 167, Golden Eggs 27 | 0 | Move 14, Bomb + Rocket. The last eggs free the bridges to the Pumpkins on the right. Keep a line attack for that side. This turn removed nine Pumpkins. |
| [453](../Gallery.html#level453) | 19 | Severe | 3 / 1 | Golden Eggs 176, Crates 145 | 1 | Move 10, Rocket + Bomb. Cut through the Crates on both sides to reach the corner nests. Here one combination removed seven Crates and collected four Rainlights and four eggs. |
| [454](../Gallery.html#level454) | 18 | Hard | 24 / 21 | Petals 103, Storm Bells 98 | 2 | Move 10, Rainbow Orb + Bomb. Aim into the lower Storm Bells and release the Reels early. All four Bells cleared here, but the new Petals left more work. |
| [455](../Gallery.html#level455) | 23 | Hard | 25 / 18 | Syrup 137, Emeralds 94 | 2 | Move 12, Golden Seeker + Rainbow Orb. Push a blast along the Emerald tracks toward the Cameras and bottles on the right. This turn cleared six Emeralds, then spread Syrup to eight squares. |
| [456](../Gallery.html#level456) | 21 | Severe | 3 / 2 | Spirits 175, Snap Blooms 138 | 0 | Move 13, Rainbow Orb + Rain Seeker. Keep hitting the Spirit Boxes along the bottom as the flower beds open. This chain released 18 Spirits while clearing three Snap Blooms. |
| [457](../Gallery.html#level457) | 26 | Severe | 1 / 1 | Volts 178, Snow 135 | 0 | Move 19, Bomb + Rainbow Orb. Keep charging the lower left Coils while clearing the Turtle lane. One turn finished a Turtle, seven Snow cells and eleven Volts. |
| [458](../Gallery.html#level458) | 21 | No sample clear | 0 / 0 | Sculptures 180, Swords 180 | 0 | Move 11, Rainbow Orb + Rocket. Drive attacks below the ice toward the central racks and bottom Sculptures. This hit cleared four Sculptures, nine Swords and three Fish. |
| [459](../Gallery.html#level459) | 23 | Mixed | 27 / 32 | Golden Eggs 120, Linen Sprouts 66 | 0 | Move 7, Rainbow Orb + Rocket. Reach the two left columns with a row attack from the open Violet side. This cascade collected twelve eggs and six Linen Sprouts. |
| [460](../Gallery.html#level460) | 21 | Very hard | 10 / 6 | Golden Eggs 163, Pumpkins 135 | 1 | Move 11, Rocket + Rocket. Collect Suns, Leaves and Hearts to open the vault. Aim the next pair across the newly exposed area. This turn earned 14 Coins and three eggs. |

## Levels 461–470

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [461](../Gallery.html#level461) | 24 | No sample clear | 0 / 0 | Crates 180, Syrup 180 | 0 | Move 18, Rainbow Orb + Rocket. Make a route through the Crates before pushing Syrup across it. This turn covered 25 cells and the clear still needed all 24 moves. |
| [462](../Gallery.html#level462) | 19 | No sample clear | 0 / 0 | Swords 180, Soil 180 | 1 | Move 10, Bomb + Bomb. Send a wide blast through the lower racks while hens are out. This one collected 17 Swords and nine eggs and cleared three Soil cells. |
| [463](../Gallery.html#level463) | 16 | No sample clear | 0 / 0 | Snow 180, Rainlights 176 | 0 | Move 9, Bomb + Rainbow Orb. Open the Turtle lane through the middle cabinets. Follow with another blast before the snowmen return. This turn cleared 21 Snow cells. |
| [464](../Gallery.html#level464) | 25 | Severe | 2 / 3 | Volts 175, River Fish 150 | 5 | Move 19, Rocket + Rainbow Orb. Start charging the two bottom Coils before the last Fish leave. This chain collected eleven Volts with two Fish, then one Volt remained. |
| [465](../Gallery.html#level465) | 20 | Mixed | 36 / 31 | Petals 88, Guardian Seals 82 | 0 | Move 5, Rocket + Rocket. Hit the sheet edges while clearing Violets. Leave an attack for the three newly exposed Seals and check the Reels before chasing the last Petals. |
| [466](../Gallery.html#level466) | 18 | Very hard | 8 / 5 | Golden Eggs 165, Guardians 153 | 0 | Move 11, Bomb + Rocket. Push through the Guardians to the two bottom rows. The patterned Eggs at the top use a separate counter. This turn collected seven Golden Eggs. |
| [467](../Gallery.html#level467) | 17 | No sample clear | 0 / 0 | Snow 180, River Fish 174 | 0 | Move 12, Rocket + Bomb. Open both upper Reservoirs early, then sweep the bottom Spirit Boxes while hitting exposed Snow. One chain advanced all three goals. |
| [468](../Gallery.html#level468) | 19 | No sample clear | 0 / 0 | Swords 179, Syrup 176 | 5 | Move 9, Rainbow Orb + Golden Seeker. Break a path through the flowers toward the left racks. One push collected 13 Swords and hit a Storm Bell while covering 14 cells with Syrup. |
| [469](../Gallery.html#level469) | 20 | Hard | 17 / 13 | Golden Eggs 149, Turtles 149 | 0 | Move 12, Rainbow Orb + Bomb. Save the broad blast for the turn with thirteen hens. Here the chain delivered the Turtle and collected 35 eggs before the hens moved. |
| [470](../Gallery.html#level470) | 16 | No sample clear | 0 / 0 | River Fish 180, Locker Jewels 172 | 1 | Move 8, Rainbow Orb + Rocket. Hit several sheet edges in one turn. Removing the last pin let the cascade reach the Reservoirs and Lockers for six Fish and twelve Jewels. |

## Levels 471–480

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [471](../Gallery.html#level471) | 19 | No sample clear | 0 / 0 | Volts 180, Petals 176 | 0 | Move 19, Rainbow Orb + Bomb. Charge the edge Coils throughout the level. The last move collected 21 Volts, so a nearly empty board can still hide a large shortfall. |
| [472](../Gallery.html#level472) | 16 | Very hard | 14 / 12 | Golden Eggs 154, Storm Bells 118 | 1 | Move 9, Bomb + Bomb. Follow the hen clockwise around the corners. This blast reached her twice and cleared four Storm Bells on the right. |
| [473](../Gallery.html#level473) | 20 | No sample clear | 0 / 0 | Snow 180, Swords 177 | 0 | Move 12, Rainbow Orb + Golden Seeker. Shift attacks toward the lower right Sword Racks as the nests disappear. This chain removed 17 Swords and seven Snow cells. |
| [474](../Gallery.html#level474) | 18 | Hard | 21 / 19 | Turtles 135, Sculptures 118 | 3 | Move 4, Rocket + Bomb. Cross the upper Violets to make space, then hit the Sculptures below the four Turtles. This early chain cleared 15 Violets. |
| [475](../Gallery.html#level475) | 19 | Very hard | 6 / 4 | Golden Eggs 170, Briar Plates 127 | 7 | Move 7, Rainbow Orb + Rocket. Reach the bottom Camera through the nests. This attack cleared the Camera, three Briar Plates and ten eggs. Keep a second pair for the remaining hens. |
| [476](../Gallery.html#level476) | 22 | Hard | 21 / 14 | Syrup 145, Snap Blooms 111 | 2 | Move 11, Rainbow Orb + Rain Seeker. Open both bottles first. Run a blast from the Syrup through the newly opened beds and cabinets. One chain covered 52 cells here. |
| [477](../Gallery.html#level477) | 20 | Severe | 1 / 0 | Snow 179, Linen Sprouts 172 | 2 | Move 11, Rocket + Rainbow Orb. Work through the lower right Guardians while breaking snowmen. This turn removed seven Guardians, three Linen Sprouts and ten Snow cells. |
| [478](../Gallery.html#level478) | 18 | Very hard | 8 / 9 | Volts 163, Storm Bells 129 | 1 | Move 7, Golden Seeker + Rainbow Orb. Aim at the bottom corners to hit both Bells while charging the Coils. This chain advanced all four counters. |
| [479](../Gallery.html#level479) | 24 | Very hard | 13 / 9 | River Fish 158, Crates 144 | 2 | Move 18, Bomb + Bomb. Make space on the right for the Reservoirs. The eggs often finish early. This turn collected three Fish and another pair caught the final two. |
| [480](../Gallery.html#level480) | 18 | Hard | 14 / 18 | Swords 141, Turtles 127 | 0 | Move 8, Rocket + Rainbow Orb. Unlock both vaults as you hit the pins to the right. The exposed board gave this chain two Seals, a Turtle, four Coins and 16 Swords. |

## Levels 481–490

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [481](../Gallery.html#level481) | 25 | No sample clear | 0 / 0 | Guardians 180, Rainlights 174 | 0 | Move 19, Rainbow Orb + Bomb. Open the Reels above the four left columns to let Guardians enter. This late pair collected ten Guardians and five Petals. |
| [482](../Gallery.html#level482) | 19 | Severe | 1 / 3 | Golden Eggs 175, Snap Blooms 170 | 1 | Move 19, Rainbow Orb + Rocket. Clear space across the central flower beds for attacks on the nests to the left. The last turn still needed 20 eggs and two flowers. |
| [483](../Gallery.html#level483) | 16 | Severe | 0 / 2 | Snow 178, Violets 171 | 0 | Move 12, Rainbow Orb + Rain Seeker. Drive a pair toward both bottom Bells. This chain cleared both, took out twelve Violets and cleared 23 Snow cells. |
| [484](../Gallery.html#level484) | 18 | Very hard | 5 / 4 | Sculptures 168, Linen Sprouts 166 | 0 | Move 11, Bomb + Rocket. Use the turn with hidden hens to work on the right wall. When the hens reappear, sweep across from the Reservoirs. One chain caught five Fish. |
| [485](../Gallery.html#level485) | 16 | Severe | 3 / 3 | Locker Jewels 174, Snow 151 | 10 | Move 10, Bomb + Rainbow Orb. Charge Lockers on the left before the final turns. This pair reached the two remaining Cameras, collected 17 Locker Jewels and cleared three Snow cells. |
| [486](../Gallery.html#level486) | 16 | Very hard | 4 / 7 | Turtles 167, Snap Blooms 164 | 2 | Move 11, Rainbow Orb + Rainbow Orb. Thin the flower beds below the Guardians to open an exit for the two Turtles. This hit cleared nine flowers and delivered one Turtle. |
| [487](../Gallery.html#level487) | 17 | Severe | 2 / 1 | Syrup 177, Crates 159 | 1 | Move 11, Bomb + Rain Seeker. Push Syrup through the Crates on the left while the right nests change. This move covered 17 more cells and removed four Crates. |
| [488](../Gallery.html#level488) | 21 | Very hard | 13 / 8 | Soil 159, Golden Eggs 129 | 0 | Move 9, Rainbow Orb + Golden Seeker. Time a broad hit to reach the Bells and the active hens together. This chain cleared all four Bells, earned 37 eggs and cleared eleven Soil cells. |
| [489](../Gallery.html#level489) | 19 | Severe | 1 / 0 | Rainlights 179, River Fish 177 | 0 | Move 11, Rocket + Bomb. Open the two Reservoirs before finishing the cabinets. A pair that reaches both can collect Rainlights while the Fish are moving. |
| [490](../Gallery.html#level490) | 21 | Severe | 3 / 3 | Snow 174, Golden Eggs 164 | 3 | Move 14, Bomb + Bomb. Remove the pins on each sheet before aiming through the Lantern lanes. This turn collected all four Lanterns, two eggs and ten Snow cells. |

## Levels 491–500

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [491](../Gallery.html#level491) | 24 | No sample clear | 0 / 0 | Pumpkins 180, Turtles 178 | 1 | Move 19, Rocket + Golden Seeker. Start opening the side Reels before the Pumpkin wall is gone. This late push delivered a Turtle and removed seven Pumpkins and seven Petals. |
| [492](../Gallery.html#level492) | 16 | Very hard | 7 / 4 | Snow 169, Storm Bells 162 | 1 | Move 9, Bomb + Rainbow Orb. Keep a pair near the lower Bells as you open the Crates. This move cleared three Bells and twelve Snow cells with two Snap Blooms. |
| [493](../Gallery.html#level493) | 19 | Severe | 6 / 2 | Syrup 172, Syrup Bottles 70 | 2 | Move 12, Rainbow Orb + Bomb. Reach both bottom bottles while clearing the nests. Leave a line attack on the Syrup to carry it back through the Violet lanes. |
| [494](../Gallery.html#level494) | 19 | No sample clear | 0 / 0 | Swords 180, River Fish 128 | 3 | Move 15, Rocket + Rainbow Orb. Keep reaching the bottom racks after the first Fish appear. This chain collected 22 Swords and the next two pairs each collected four more. |
| [495](../Gallery.html#level495) | 30 | Very hard | 7 / 4 | Briar Plates 169, Frost Trellis 159 | 2 | Move 17, Bomb + Bomb. Collect Hearts, Suns and Water Drops for the vault. After it opens, use a broad hit on the ice and Briar Plates. Six Plates cleared here. |
| [496](../Gallery.html#level496) | 24 | Very hard | 14 / 12 | Volts 154, Snap Blooms 117 | 2 | Move 8, Rainbow Orb + Rainbow Orb. Aim through the lower flower beds toward the corner Coils. This move collected six Volts and cleared six flowers together. |
| [497](../Gallery.html#level497) | 19 | Hard | 17 / 12 | Turtles 145, Soil 139 | 0 | Move 7, Rainbow Orb + Bomb. Open the left lanes under the Turtles. Here twelve eggs and two Emeralds cleared, but only one Soil cell did. Check that counter before moving on. |
| [498](../Gallery.html#level498) | 17 | Severe | 0 / 3 | Snow 177, Sculptures 168 | 0 | Move 13, Bomb + Rainbow Orb. Reach the upper right Sculptures from below. This turn removed seven Sculptures and four Violets but only one Snow cell. Save a follow-up. |
| [499](../Gallery.html#level499) | 21 | Severe | 4 / 1 | Syrup 175, Storm Bells 150 | 2 | Move 15, Rocket + Rainbow Orb. Send a blast through both right columns of Bells while carrying Syrup. All four Bells cleared on this turn, with nine new squares covered. |
| [500](../Gallery.html#level500) | 18 | Reward round | 90 / 90 | None | 0 | Move 10, Rainbow Orb + Rainbow Orb. After the opening blast, combine powers in the center to reach both coin banks. This turn earned 58 coins. Use all 18 moves. |
