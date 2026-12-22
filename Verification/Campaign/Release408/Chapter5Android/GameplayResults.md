# Signed Android gameplay, levels 201–250

All 50 levels reached a first clear on the signed 0.9.219 (408) APK with 749 touchscreen actions. Each run used its Android-reserved seed, and no starting booster was selected.

**Visual defects in signed build 408.** On level 249, one sculpture collection reduced the displayed goal twice. Later the counter showed −3 before returning to its completion checkmark. On level 250, the launcher counter prematurely showed a checkmark at 18.486589 s, displayed −1 from 19.311567 s through 22.067567 s, and showed the correct checkmark at 22.102622 s. Both signed runs awarded and saved their first clears. [Level 249 sculpture capture](../Features/Chapter5/Timing/SignedGardenEvents.json) · [Level 250 launcher frames](../Features/Chapter5/Timing/L250-LauncherCounter408.webp)

Each settled attempt granted 50 coins and one star. The earned totals across the 50 observations were 2500 coins and 50 stars. The saved frontier advanced after each level and remained at 250 after the final board.

Level 201 also has frame-resolved device evidence. Its fish counter changed from 17 to 16 between 80.181 s and 80.197 s in the recording. The recording ended with four fish remaining; the saved first-clear receipt supplies the outcome. [Rendered goal-counter timing](../Features/Chapter5/Timing/ReservoirFullRun.json)

Winning routes left a median of 7.0 moves, with a range of 0–30. Levels that used the final available move were 203, 213, 231, 236, 244. Levels with one move or fewer left were 201, 203, 211, 213, 231, 232, 234, 236, 244. These are seed-specific results from planner-assisted play.

The audit checked every reported HUD decrement and its timestamp against the seed-specific Unity move plan. Android supplied the first-clear and reward receipts. Per-turn goal counts and obstacle events in the raw files come from the model plan. The recorded app logs showed zero matching managed, native crash, rendering or ANR errors across the successful runs.

The color comparison covers the opening objective icons and counts using the prior live Unity GameplayScreen captures. Crops above the review thresholds were None. The paired sheets retain the raw comparison.

[Per-level table](LevelResults.csv) · [Gesture times and objective plans](GestureResults.csv) · [Verification data](DeviceResults.json)

| Levels | Android openings | Objective crops, Unity and Android |
| --- | --- | --- |
| 201–210 | [Openings](AndroidBoards201-210.webp) | [Objective HUD](OpeningObjectives201-210.webp) |
| 211–220 | [Openings](AndroidBoards211-220.webp) | [Objective HUD](OpeningObjectives211-220.webp) |
| 221–230 | [Openings](AndroidBoards221-230.webp) | [Objective HUD](OpeningObjectives221-230.webp) |
| 231–240 | [Openings](AndroidBoards231-240.webp) | [Objective HUD](OpeningObjectives231-240.webp) |
| 241–250 | [Openings](AndroidBoards241-250.webp) | [Objective HUD](OpeningObjectives241-250.webp) |

The level table includes two additional Unity model routes for each board, one on the authored seed and one on an independent seed. Across the signed Android run and these two model runs, levels with at most one move left on at least two of the three routes were 201, 213, 232, 241. [Offline route audit](Planner/OfflinePlanAudit.json)

The signed video timing audit recorded 73 sustained decreases of a positive obstacle objective numeral. The underlying timing ledger also identifies transitions obscured by animation, missing from the clip or represented by a completion checkmark. [Signed goal-counter timings](Planner/DeviceRouteTiming.json)

Frame-by-frame visual observations cover 20 obstacle sequences on levels 218, 231, 235, 240, 241, 249. Each includes its displayed frames, image coordinates and visibility limits. [Signed obstacle animation frames](../Features/Chapter5/Timing/SignedGardenEvents.json)

The reference comparisons document which hits, releases and board outcomes can be seen in both games. Exact frame timing across apps, refill distribution and competing capture-order cases remain unverified. [Comparison with the reference recordings](../Features/Chapter5/Timing/ReferenceOrder.md)

The signed opening boards and objective comparisons were manually reviewed for 50 levels. The verification data links each observation to the SHA-256 of its Android opening screenshot.

Level 225 interruption. The midnight Daily Gift overlay on Home showed a failed claim, a retry instruction and a Close control. The level-entry attempt timed out with zero board inputs. A later attempt reached a signed first clear. [Captured screen](PriorAttempts/L225-1796432072317301200/L225-EntryTimeout.webp)

Level 241 interruption. The Android opening showed 19 moves and its three initial targets. The offline planner exhausted its search budget for seed 3724124013 before sending a board gesture. This attempt supplies no result on that seed's playability. A later attempt reached a signed first clear. [Captured screen](PriorAttempts/L241-1796432191458697900/L241-Failure.webp)

The deeper native search subsequently cleared the original level 241 seed 3724124013 in 18 of 19 moves. The per-level table gives the separate signed Android replay and its assigned seed. [Original error and verified native playback](Planner/Deep241-3724124013.zip)

The level 250 chapter chest granted 1,000 coins and three of each starting booster and tool once. The grant survived a cold launch. Tapping the level 251 notice left the attempt and life balances unchanged. [Finale and cold-launch evidence](Chapter5Finale.json)

The first level 225 fixture had one simulated daily claim while its new local reward authority had zero. Closing the failed claim preserved the wallet. A matched control granted 50 coins once and retained the reward after a cold launch. [Matched daily gift control](DailyGiftMatchedControl.json)
