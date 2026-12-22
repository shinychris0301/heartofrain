# Difficulty and play notes for levels 401–450

[Stage spreadsheet](Difficulty.csv) · [Every power-up pair on the primary clears](ComboTurns.csv) · [Attempt records](DifficultyTrials.zip) · [Verification totals](Summary.json)

**Review 407, 411, 421, 426, 431, 433, 439, 441, 450 first.** Neither strategy cleared these stages in 180 attempts per level. Each still has a documented winning route. Levels 401 and 405 gave the player room to learn the two new obstacles. The difficulty rose sharply on the adjacent shorter boards.

| Stage | What happened during play |
|---|---|
| [407](../Gallery.html#level407) | The median unfinished Volt count was 81 out of 99. The winning route took 15 of 16 moves. Repeated Coil releases mattered more than the early Egg matches. |
| [420](../Gallery.html#level420) and [445](../Gallery.html#level445) | The supplied player lost seven boards on each. Briar Plates remained in 167 of 167 losses on 420 and 175 of 176 losses on 445. On 445 the player also has to expose the Reservoirs behind narrow sheets. |
| [431](../Gallery.html#level431) | All 180 attempts left both Turtles, at least 46 Swords and at least 38 Snow. Only eight attempts paired a Rainbow Orb. The primary route used five Orb pairs and finished on move 22 of 22. In the [recording](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level431_A1_Win.json) a single Orb and Rocket turn took the Sword count from 34 to four. |
| [450](../Gallery.html#level450) | Pins remained in 80 of 180 attempts. All 180 still had Snow. The primary route finished on move 16 of 16. The supplied player [bought a five-move Continue](../../../Evidence/MatchVillains237/Derived/Campaign401_500/EarnedContinues/Spend.json) with two Snow remaining and used move 17 to win. |

## How to read the stage tables

**Goals / pairs** gives the wins out of 90 for the goal-focused strategy and the combination-first strategy, respectively. Both used power-up pairs. **Left unfinished** shows the two most frequent outstanding objectives and how many losses included each. Counts can overlap. An unreleased Reel can keep the level active when the visible Petal count is zero. **Ref. losses** comes from the supplied [recorded playthrough](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Pacing.json). The example move comes from the separate primary winning route and can differ on a fresh opening.

The ratings use the combined 180 attempts. **No sample clear** means zero wins, **Severe** means 1–8, **Very hard** 9–26, **Hard** 27–53, **Mixed** 54–116, and **Forgiving** 117–180. These are screening thresholds for this review. A human clear rate cannot be inferred. No level budget, refill rule or obstacle position changed.

[401–410](#levels-401410) · [411–420](#levels-411420) · [421–430](#levels-421430) · [431–440](#levels-431440) · [441–450](#levels-441450)

## What was measured

* A [standalone .NET player](Player.cs) loaded the compiled game board assembly and applied 170,425 accepted taps and swaps in 9,000 unboosted runs. Every run ended in a win or a move-limit loss. The two strategies used matching seeds and decision variation. Starting items, tools, extra moves, previews of future fills, rewinds and route data were excluded. The player reads legal moves and the settled pieces. It masks the inside of pinned Blueprints and gives Snow ground credit only on exposed tiles. One in three seeds favors making powers, one emphasizes goal contacts and one uses the base scores.
* Goal-focused choices won **418 of 4,500** with 8,191 power pairs. Prioritizing combinations won **382 of 4,500** with 12,599 pairs. That priority found 159 wins missed by the goal-focused player and missed 195 others. The two strategies share the same short planning horizon, which can miss multi-move setups in a restricted opening such as 431.
* The runner checked move cost and board validity after each input. It checked the checkpoint fingerprint after each of 20,790 adjacent power swaps across all 15 pair types. Ground, raised figure and pin changes were reconciled with the board, including 76,466 Snow collections and 26,791 released pins. The timed Syrup checks matched 40,936 new cells to their step snapshots and floor counters.
* A [separate replay](Witness.cs) reproduced the [50 original solutions](../WinningReplays.zip) in 663 moves with 169 power pairs. Each combo row includes the full turn and any cascade. Positive progress means fewer targets remain. The supplied campaign recorded 88 board losses, 15 levels without a prior loss and 224 power pairs on winning attempts. The original playthrough differs in refill seeds, inventory and availability of Continues.
* After the Rain Key timing fix on 435 and 450, all 9,000 fresh attempts and the 50 primary solutions were replayed. The same attempts produced identical inputs, goal counts, outcomes and terminal fingerprints. All 169 recorded combination turns matched the [pre-fix results](BeforeKeyTiming.json). Only the assembly identifier is excluded from that comparison. These records check board outcomes. They contain no animation times.
* These runs use the managed board assembly outside Unity. They do not measure screen rendering, touch input, tutorial presentation or device performance. See the [rendered motion review](../Motion/Gallery.html) for the visual checks.

## Reproduce

After compiling the project with Unity 2022.3.62f3, run the following from the repository root on E with .NET 10 available. The runner uses a maximum of three workers and keeps temporary files under `.verification-cache/Chapter9`. Rebuilding the assembly can change its hash.

```powershell
$review = 'Verification/Campaign/Chapter9/PlayerReview'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2 -Witness
./.venv/Scripts/python -B "$review/publish.py"
```

## Levels 401–410

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [401](../Gallery.html#level401) | 30 | Forgiving | 85 / 82 | Snow 13, Crates 1 | 0 | Move 7, Rainbow Orb + Rocket. Use the space above the Crates to set up a wide blast. Hit the white ground again after the figures break. |
| [402](../Gallery.html#level402) | 16 | Very hard | 6 / 9 | Snow 165, Emeralds 123 | 0 | Move 5, Rainbow Orb + Rainbow Orb. Clear groups of raised figures together, then cover the exposed bed before it grows back. The two Emeralds often outlast the first blast. |
| [403](../Gallery.html#level403) | 16 | Very hard | 14 / 10 | Snow 148, Storm Bells 146 | 0 | Move 10, Rainbow Orb + Golden Seeker. Reserve a wide hit for the charged Storm Bells. A turn that also hits Pumpkins and Snow saves a separate cleanup move. |
| [404](../Gallery.html#level404) | 21 | Severe | 4 / 1 | Snow 175, Guardians 156 | 2 | Move 12, Rocket + Rainbow Orb. Open a path to the Turtle while thinning the Guardians. Use the same vertical line to clear exposed Snow. |
| [405](../Gallery.html#level405) | 35 | Forgiving | 89 / 90 | Knights 1 | 0 | Move 7, Golden Seeker + Rainbow Orb. Strike several sheet edges in one turn. Follow the rolling edges with a second blast against the exposed Knights. |
| [406](../Gallery.html#level406) | 19 | Very hard | 5 / 7 | Linen Sprouts 168, Violets 59 | 1 | Move 10, Rocket + Rainbow Orb. Reach the Linen Sprouts with power-ups made in the Violet lanes. Watch for new Sprouts after a refill. |
| [407](../Gallery.html#level407) | 16 | No sample clear | 0 / 0 | Volts 180, Sculptures 157 | 1 | Move 7, Bomb + Rocket. Charge Coils immediately. One release only supplies part of the 99-Volt target. Aim crossing lanes through Coils and Sculptures. |
| [408](../Gallery.html#level408) | 21 | Severe | 0 / 2 | Snap Blooms 172, Swords 170 | 4 | Move 15, Golden Seeker + Bomb. Release the Reels early so the Petal counter reflects what remains. Aim at Sword Racks and flowers on the same turn. |
| [409](../Gallery.html#level409) | 25 | Severe | 1 / 0 | Snow 179, River Fish 176 | 0 | Move 14, Rainbow Orb + Bomb. Start the Reservoir chain before working on Emeralds. Leave room for fish to emerge from the capsules while Snow is still exposed. |
| [410](../Gallery.html#level410) | 24 | Very hard | 17 / 8 | Snow 155, Spirits 128 | 0 | Move 7, Rocket + Rainbow Orb. Remove the 18 pins before relying on hits to the Spirits beneath. Save a line attack for the exposed bank. |

## Levels 411–420

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [411](../Gallery.html#level411) | 20 | No sample clear | 0 / 0 | River Fish 180, Pumpkins 175 | 1 | Move 11, Rocket + Rainbow Orb. Open the capsules while breaking Pumpkins. A zero Petal counter can still hide work in unreleased Reels. |
| [412](../Gallery.html#level412) | 21 | Hard | 19 / 15 | Syrup 146, Knights 93 | 3 | Move 8, Rainbow Orb + Rocket. Carry Syrup through the Knights with a line blast. Keep the Turtle lane clear as the board refills. |
| [413](../Gallery.html#level413) | 16 | Severe | 6 / 2 | Linen Sprouts 171, Snow 159 | 2 | Move 11, Rainbow Orb + Bomb. Break into the Linen Sprout lanes first. Use a wide follow-up that catches the bells and the small Snow patches together. |
| [414](../Gallery.html#level414) | 18 | Severe | 0 / 1 | Snow 179, River Fish 119 | 6 | Move 10, Rainbow Orb + Golden Seeker. Revisit the snow exposed by Eggs. A hit on the covering piece leaves the Snow for a later hit. |
| [415](../Gallery.html#level415) | 21 | Very hard | 10 / 9 | Petals 161, Locker Jewels 140 | 1 | Move 10, Rainbow Orb + Rainbow Orb. The 42-pin panel takes repeated contacts. Free it early enough to clear the Locker quota and the Petals left by Reels. |
| [416](../Gallery.html#level416) | 18 | Severe | 1 / 2 | Snow 177, Crates 167 | 0 | Move 7, Rocket + Bomb. Direct a Rocket and Bomb through the Crates toward a Launcher. Then target newly exposed Snow. |
| [417](../Gallery.html#level417) | 21 | Severe | 1 / 0 | Syrup 178, Swords 175 | 4 | Move 10, Rainbow Orb + Rocket. Break the Syrup Bottle early and use its coverage to start a sweeping power. Keep hitting Sword Racks during the spread. |
| [418](../Gallery.html#level418) | 17 | Very hard | 5 / 4 | Snow 161, Sculptures 158 | 5 | Move 11, Bomb + Rainbow Orb. Time the blast for the Turtle lane after releasing a Reel. This lets the same wave reach Petals and Sculptures. |
| [419](../Gallery.html#level419) | 18 | Mixed | 32 / 27 | Soil 121, Rainlights 82 | 1 | Move 8, Rainbow Orb + Rainbow Orb. Work inward from the exposed soil. Aim a broad power at the Launchers and Cabinets while Eggs are still in play. |
| [420](../Gallery.html#level420) | 18 | Very hard | 6 / 7 | Briar Plates 167, Snow 149 | 7 | Move 7, Rain Seeker + Rainbow Orb. Clear Camera threats before saving powers for a larger combination. Check which Briar Plates are still raised or flat. |

## Levels 421–430

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [421](../Gallery.html#level421) | 23 | No sample clear | 0 / 0 | Linen Sprouts 180, Frost Trellis 180 | 2 | Move 15, Rocket + Rainbow Orb. Aim repeatedly through the Trellis and the Linen Sprouts behind it. Breaking one boundary leaves substantial work. |
| [422](../Gallery.html#level422) | 16 | Severe | 4 / 4 | Swords 168, Snow 159 | 1 | Move 7, Bomb + Bomb. Sweep the Sword Rack faces while the board is open. Leave time to clear the Snow after the figures are gone. |
| [423](../Gallery.html#level423) | 16 | Severe | 1 / 1 | Snow 178, Linen Sprouts 175 | 2 | Move 4, Rainbow Orb + Rocket. Target Knights early. The Linen Sprouts cover 18 more Snow cells, so a late reveal can leave too much cleanup. |
| [424](../Gallery.html#level424) | 16 | Severe | 2 / 1 | River Fish 174, Syrup 171 | 1 | Move 8, Rocket + Rocket. Spread Syrup from a coated lane while opening Reservoirs. Start freeing all three Turtles before the final fish are released. |
| [425](../Gallery.html#level425) | 18 | Very hard | 11 / 7 | Sculptures 162, Coins 146 | 4 | Move 7, Bomb + Rainbow Orb. Open the nine-pin sheet, then watch the vault’s required color as it changes. Reserve powered hits for Sculptures. |
| [426](../Gallery.html#level426) | 17 | No sample clear | 0 / 0 | Swords 180, Snow 180 | 1 | Move 13, Rainbow Orb + Rainbow Orb. Keep working the Sword Racks while clearing Snow. Taking out the Launcher alone rarely leaves the board close to finished. |
| [427](../Gallery.html#level427) | 22 | Very hard | 5 / 4 | Volts 170, Sculptures 160 | 0 | Move 13, Rainbow Orb + Golden Seeker. Charge Coils before the last flowers open. Use the returned power to collect Volts while the Sculptures are exposed. |
| [428](../Gallery.html#level428) | 16 | Very hard | 9 / 11 | Petals 160, Rainlights 118 | 3 | Move 4, Bomb + Rocket. Trigger the Reel while there is time to sweep the new Petals. Aim through Cabinets on the follow-up. |
| [429](../Gallery.html#level429) | 19 | Severe | 0 / 1 | Snow 179, River Fish 176 | 1 | Move 12, Rainbow Orb + Bomb. Open both Reservoirs early. Sweep across the fish and Snow after the capsules split. |
| [430](../Gallery.html#level430) | 25 | Very hard | 2 / 8 | Soil 170, Linen Sprouts 165 | 6 | Move 4, Rain Seeker + Rainbow Orb. Free the upper Lasers and the lower Lantern bank independently. Clear Sprouts in the Lantern lanes to reach the soil underneath. |

## Levels 431–440

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [431](../Gallery.html#level431) | 22 | No sample clear | 0 / 0 | Swords 180, Turtles 180 | 0 | Move 15, Rainbow Orb + Rocket. Expand the tiny upper-left play area. Build Orb pairs for the distant racks and clear the rack directly under the two Turtles. |
| [432](../Gallery.html#level432) | 16 | Severe | 5 / 3 | Syrup 169, Snap Blooms 167 | 0 | Move 11, Rainbow Orb + Bomb. Carry Syrup into the flowers with a broad combination. Keep the four Storm Bells inside later blast paths. |
| [433](../Gallery.html#level433) | 20 | No sample clear | 0 / 0 | Snow 180, Spirits 174 | 0 | Move 13, Bomb + Rainbow Orb. Open the Spirit Boxes early. Their shared quota can absorb several turns while the Snow still needs its own hits. |
| [434](../Gallery.html#level434) | 16 | Very hard | 6 / 6 | Guardians 157, Petals 149 | 2 | Move 11, Rainbow Orb + Rocket. Release Reels on both edges before the last few moves. Sweep the new Petals while hitting the Guardians. |
| [435](../Gallery.html#level435) | 20 | Very hard | 15 / 5 | Volts 158, Snow 141 | 0 | Move 5, Bomb + Rainbow Orb. Open the sheet over the Coils before chasing Volts. Keep both key ends clear as Eggs and Snow come off. |
| [436](../Gallery.html#level436) | 19 | Hard | 19 / 14 | Snow 146, Petals 111 | 1 | Move 11, Bomb + Rainbow Orb. Release Petals early. Try to take them and the ground Snow in the same sweep. |
| [437](../Gallery.html#level437) | 18 | Severe | 2 / 2 | Syrup 175, Guardians 170 | 5 | Move 10, Rain Seeker + Rainbow Orb. Prioritize Syrup Bottles. A wave starting on coated ground can reach Guardians while filling remaining gaps. |
| [438](../Gallery.html#level438) | 21 | Severe | 0 / 2 | Syrup 176, Snap Blooms 175 | 1 | Move 10, Golden Seeker + Rain Seeker. Break large sections of Trellis to open the Turtle paths. Watch for isolated Syrup gaps after the refill. |
| [439](../Gallery.html#level439) | 18 | No sample clear | 0 / 0 | Sculptures 180, Snow 180 | 0 | Move 7, Rainbow Orb + Bomb. Break Sculptures and Reservoirs early to expose the 32 covered Snow cells. Leave moves for fish and a second pass over the ground. |
| [440](../Gallery.html#level440) | 21 | Severe | 2 / 1 | Watch Lanterns 177, Locker Jewels 172 | 1 | Move 8, Bomb + Rocket. Finish the Locker quota to reconnect the Lantern lanes. Avoid spending turns on a blocked exit while the bank is closed. |

## Levels 441–450

| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |
|---|---:|---|---:|---|---:|---|
| [441](../Gallery.html#level441) | 22 | No sample clear | 0 / 0 | Snap Blooms 180, Sculptures 179 | 1 | Move 13, Rainbow Orb + Rainbow Orb. Use a coated tile to start a broad blast before the final flower clears. The full Syrup target is easy to leave untouched. |
| [442](../Gallery.html#level442) | 16 | Very hard | 4 / 5 | Snow 171, Frost Trellis 129 | 0 | Move 5, Rocket + Rainbow Orb. Break through the Knights and Trellis early. Much of the Snow is hidden until those obstacles open. |
| [443](../Gallery.html#level443) | 18 | Very hard | 5 / 6 | Soil 169, Snap Blooms 152 | 2 | Move 9, Rainbow Orb + Rocket. Open the soil under the bell and flower banks. Aim through the Turtle lane during the same sweep. |
| [444](../Gallery.html#level444) | 18 | Very hard | 6 / 9 | Snow 165, Guardians 143 | 0 | Move 10, Rocket + Rainbow Orb. Spend the early moves opening the Guardians and Reels. Use a later wave to catch Petals and exposed Snow together. |
| [445](../Gallery.html#level445) | 17 | Severe | 3 / 1 | Briar Plates 175, River Fish 173 | 7 | Move 11, Bomb + Rainbow Orb. Open the narrow panels quickly to reveal Cameras, Reservoirs and Briar Plates. Leave enough turns for fish to reach the board. |
| [446](../Gallery.html#level446) | 18 | Very hard | 11 / 9 | Spirits 159, Emeralds 122 | 2 | Move 9, Rocket + Rainbow Orb. Work down the Spirit quota alongside the Emeralds. A paired line attack can also reach the two Storm Bells. |
| [447](../Gallery.html#level447) | 24 | Severe | 2 / 5 | Volts 173, Snap Blooms 135 | 1 | Move 7, Rainbow Orb + Rocket. Start charging Coils while breaking Eggs. Save a broad power for the spread of Volts and released fish. |
| [448](../Gallery.html#level448) | 16 | Severe | 2 / 0 | Snow 178, Rainlights 161 | 4 | Move 7, Rainbow Orb + Rocket. Time the Cabinet colors while opening the Guardians. Leave a second hit for the 12 Snow cells. |
| [449](../Gallery.html#level449) | 22 | Severe | 1 / 1 | Linen Sprouts 177, Syrup 175 | 1 | Move 9, Rocket + Golden Seeker. Spread Syrup early while clearing the Turtle lane. Save a late blast for the Sprouts and fish that survive the refill. |
| [450](../Gallery.html#level450) | 16 | No sample clear | 0 / 0 | Snow 180, Storm Bells 178 | 1 | Move 15, Rocket + Rainbow Orb. Release the three sheets and key ends early. The Jewel Cases hide another 18 Snow cells, so plan a sweep after they open. |
