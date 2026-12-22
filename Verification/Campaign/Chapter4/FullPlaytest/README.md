# Chapter 4 player playtest

## LDPlayer attempt results

All 50 levels from 151 through 200 reached a verified result on one LDPlayer guest on 3 December 2026. The seven clears were levels 155, 157, 167, 181, 182, 185, and 193. The other 43 attempts reached the move limit and settled as normal losses. Across the 1,134 accepted touchscreen actions, the receipts account for moves, remaining objectives, lives, coins, stars, and booster inventory. [Per-level difficulty and opening screenshots](Difficulty.md) · [Android receipts](LDPlayerEvidence.json)

The playtest used the approved Watch Lantern QA20 build, Unity 2022.3.62f3, and normal board playback. Each stage opened through Home and the normal level preview. A forward-only move selector sent real touchscreen taps and swipes and followed the first-visit guides. The QA profile entered each level independently, with empty starting-booster and in-level tool inventories. The five wins from level 167 onward also reached the visible Home reward flow. The level 155 and 157 receipts verify the committed rewards and show the final cascades.

## Difficulty

The chapter rates as 2 introductory, 3 moderate, 16 demanding, and 29 severe levels. Levels 151 and 160 are the tightest from the evidence. All six solved routes across those two stages leave at most three moves, and both LDPlayer attempts still had multiple objectives at the move limit. Level 186 collected five of its 123 required Volts in the Android attempt, and one configured route uses all 24 moves. Levels 182 and 185 gave the test substantially more room, with 20 and 19 moves left respectively. [Difficulty and the main bottleneck for each level](Difficulty.md)

The ratings combine the LDPlayer sample with three fresh Unity model attempts per level on the standard and retry seeds. Those 150 fixed-seed attempts reproduced 21 clears and 129 normal losses. Another set of 150 successful route replays establishes that the configured seeds can be cleared within budget. The tiers describe the pressure seen in these samples. Move choices, refills, and booster use can change an individual player's outcome. [Per-level model results and solve margins](Difficulty.md#results-by-level) · [Native route results](../RouteResults.json)

## Obstacle and tutorial findings

The Android opening comparison matched 4,311 playable cells and 2,256 obstacle anchors, including their positions, starting damage states, directions, and explicit color variants. All six guided gestures on levels 161, 181, 182, and 185 reached the expected move counts. The Unity fixtures also checked rejected gestures, four retries, and access to owned tools when the guides end. [Feature coverage](Features.md) · [Side-by-side source openings](../Gallery.html) · [Opening and guide audit](LDPlayerEvidence.json)

- **Frost Trellis.** Level 169's first Bomb removed 85 panes and revealed the expected 44 soil cells, 15 Eggs, 15 Pumpkins, and 44 Knights. Both stair-step walls on level 198 showed continuous bronze corners and distinct glass facets on LDPlayer. In the Unity impact fixture the first six panes shattered in sequence and the adjoining wall stayed intact. [Level 198 on LDPlayer](Openings/L198.webp) · [Shatter footage and timing](../FrostTrellis/Shatter/README.md)
- **Blossom Reel.** Level 181's first match wound the Reel. The petal counter rose on discharge. The first swipe on level 182 left 24 petal beds, 24 crates, and 39 moves. The Unity render check identified all 24 beds under gems and verified the shared preview and HUD petal art. [Level 182 on LDPlayer](Openings/L182.webp) · [Petal bed and discharge evidence](../BlossomReel/README.md)
- **Watch Lantern.** Level 185 accepted the two guided swipes and cleared in 21 moves. A focused test on the same APK showed the Lantern holding, freeing, and recapturing a power-up. A tap and a swipe on the held power spent zero moves. The Unity fixtures also checked shared holding and Reduced Motion. [Level 185 on LDPlayer](Openings/L185.webp) · [Capture, release, and recapture](../WatchLantern/CaptureLight/Level185-CaptureAndRelease.mp4)

The source footage leaves some initial tile colors, buried soil, reserve distributions, and edge cases for target selection unresolved. These cases are identified in the feature report. [Reference limits](Features.md#reference-limits)

## Focused LDPlayer feature checks

These checks used the same QA20 build and guest after the unboosted attempts. [Feature receipts](LDPlayerFeatures.json)

| Level | Feature | Result |
| --- | --- | --- |
| 151 | Continue and recovery | The move-limit offer returned on cold launch with the same board. Spending 900 QA coins granted five moves and retained the attempt, goals, and lives. A second cold launch restored the purchased board and balance. [Restored board](FeatureCaptures/L151-ContinueRestoredBoard.webp) |
| 161 | Frost lesson and starting powers | The reversed swipe spent no move. The guided moves cracked and healed three panes, then delivered the selected Rocket and Rainbow Orb. Starting stock charged each selection once. [Cracked panes](FeatureCaptures/L161-ThreeCrackedPanes.webp) · [Powers after healing](FeatureCaptures/L161-DeferredRocketAndOrb.webp) |
| 169 | Starting power restriction and chamber reveal | The stocked preview disabled starting boosts. The authored lower Bomb broke all 85 panes in one move and exposed every expected objective. [Opened chamber](FeatureCaptures/L169-ChamberOpened.webp) |
| 181 | Reel winding | The reversed swipe spent no move. The guided swipe wound the Reel and restored the normal tool controls. [Wound Reel](FeatureCaptures/L181-ReelWound.webp) |
| 182 | Deferred Rocket and all four tools | The Rocket appeared after the discharge. Selecting and cancelling the Hammer kept stock intact. Hammer, Axe, Ram, and Atlas each used one item with all 39 moves still available. [Petal beds and Rocket](FeatureCaptures/L182-BedsAndStartingRocket.webp) · [Board after four tools](FeatureCaptures/L182-AllFourToolsUsed.webp) |
| 200 | Finale, rewards, and campaign frontier | A route solved against the live refill seed cleared in 13 of 25 moves through Android touchscreen inputs. The first clear granted 50 coins and one star. The chapter chest added 1,000 coins and three of every starting booster and in-level tool. Two successful cold launches showed the same balances, 200 completed levels, and the level 201 frontier. [Finale](FeatureCaptures/L200-Finale.webp) · [Chapter chest](FeatureCaptures/L200-ChapterChest.webp) · [Cold launch](FeatureCaptures/L200-ColdRelaunch.webp) · [Campaign frontier](FeatureCaptures/L200-Level201Frontier.webp) |

## Issues and scope

The completed baseline attempts produced no observed gameplay faults. Two Android screenshot transfers timed out on early level 153 runs. The harness recovered with a bounded PNG capture retry, and the successful rerun verified both gameplay and loss settlement. The error-level Unity and AndroidRuntime log from that rerun through level 200 contained no entries. Level 163 ran slowly while the host was busy and settled correctly. [Recovery and logging records](LDPlayerEvidence.json)

The first cold launch after the level 200 chest hit a native `SIGSEGV` on LDPlayer. The ARMv7 QA build was running through x86 translation, and the native trace includes `libhoudini.so`. The failed process reached game-scene load before the crash. The next launch timed out. The following two launches recovered the same save and rewards with no new crash trace. The startup cause remains open, and physical-device behavior is unverified in this pass. [Native crash trace](LDPlayerColdStartTrace.txt) · [Relaunch results](LDPlayerFeatures.json)

The installed APK was the isolated development build used for the approved Watch Lantern review. The current canonical Unity project provided separate model and rendering verification. This review concerns Chapter 4 gameplay and its local rewards. The build's Shop, social views, and event timers use demo data. [Feature and evidence scope](Features.md)
