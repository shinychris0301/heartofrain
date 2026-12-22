# Player review · Levels 451–500

16 December 2026 · Golden Heart · Unity 2022.3.62f3

[Browse the 50 stages](Gallery.html) · [Difficulty by stage](Difficulty.md) · [Compare the level 455 Blueprint](Level455/Gallery.html) · [See the petal fix](Petals454.html) · [Tutorials and tools](Tutorials.md)

**All 50 stages cleared in sequence on one LDPlayer instance.** The script made 724 legal touchscreen moves and combined power-ups 175 times. Each stage used its original move budget. It used no starting items, inventory tools, paid continues or extra moves. These were previously solved routes. The separate player simulation measured difficulty without those solutions.

## Findings and changes

| Stage | What a player can see |
|---|---|
| [453](Gallery.html#level453) | The three target counters now follow the level definition. The 33 Crates and 30 Golden Eggs precede the 16 Rainlights. [Compare the old order](Before453.png). |
| [454](Petals454.html) | The Petal counter could reach −16 in a long chain. Placement now finishes before collection and the icon has time to reach the goal. The Android replay reproduced the original issue, exposed a missing chapter marker in the worker copy and passed after the second fix. |
| [455](Level455/README.md) | An Emerald sleeve could shed purple fragments through the paper. [The timing correction](Level455/Gallery.html#fix) waits for the sheet to wind in. The final change was verified in the Unity Editor and in 183 managed replays after the QA build. The separate discrepancies in pin targeting and damage remain in the game. |
| [476](Gallery.html#level476) | Atlas immediately chooses a legal arrangement with no automatic match. The reference Magic Book asks for confirmation and its recorded shuffle spreads Syrup. The established tool behavior is unchanged. |
| [480](Gallery.html#level480) | In a separate tool-stock test, cancelling Hammer, Axe and Ram aiming preserved the board and inventory. Atlas kept 21 pins. Hammer, Axe and Ram left 20, 17 and 16 respectively, with 18 moves throughout. Each use spent one. This checks stock and input handling. The Blueprint differences also affect this board. |
| [500](Gallery.html#level500) | The player used all 18 moves and 13 pairs, earned 701 board coins and received the 50-coin first clear. The 1,000-coin chapter chest was recorded once. Restart preserved 6,701 coins, 500 stars, five lives and three of each starting item and tool. |

[Obstacle review](Obstacles.md) · [Playback samples](ObstaclePlayback.json) · [Worker comparison](DetachedGeometry.json) · [Blueprint rule experiment](Level455/Experiment/README.md)

## Difficulty and the opening lesson

The [independent trials](Summary.json) used 90 matched seeds per strategy on each of 50 stages. The player chose moves from visible positions and used all 15 pair types. Across 9,000 trials it made 176,719 inputs including 23,998 power-up combinations. No execution fault was detected. Reward round 500 is evaluated by coins. The median was 575 when prioritizing objectives and 541 when prioritizing power-up pairs.

**Review 458, 461, 462, 463, 467, 468, 470, 471, 473, 481, 491 and 494 for difficulty.** None of the 180 independent attempts on each stage cleared it. The verified Android routes still cleared all twelve. On 461, 467, 471 and 482, the route used the last available move. These results depend on the policies and seeds and cannot establish human win rates. No move limits or level masks were changed.

At 452 the independent player cleared only 13 of 180 attempts. A separate Android loss on an earlier QA build reproduced the same 21 gestures, final board and 23 remaining Pumpkins. Declining the continue spent one life. Coins, stars, inventory and completed levels stayed unchanged.

Level 451 showed the [Hen lesson](Screens/451-Introduction.webp) once. The normal chapter playthrough had no forced booster tutorial or directed move. The [Editor checks](Tutorials.md) covered the five supported languages, retry behavior, 2,400 combinations of starting items and 36 Blueprint shuffle cases. No tutorial defect was reproduced.

## Device and evidence

* The isolated QA package was `com.heartoftherain.campaignreview500`, version `0.9.235-qa500.3`, running Android 14 on a single LDPlayer guest in slot 1. Its SHA-256 was `516b1c5a6797dd9f1bf76d9e118afe706c0307e7c2ce9d9ec6259419697461a1`. The guest was shut down after verifying the restart. All 103 tracked save files across five pre-existing installations retained their hashes.
* Stages 451, 452, 472 and 498 played at normal speed. The other 46 used accelerated board playback between actions. This verified the input and final board for every move. It cannot establish physical-device frame pacing. The [normal-speed petal comparison](Petals454.html) and [Blueprint capture](Level455/Tracks/Frames/README.md) address the effects separately.
* The run checked all opening pieces, counters, goals, board fingerprints, legal gestures, pin removals and reward transitions. Across the six Blueprint boards it recorded 74 pins released and 11 sheets opened. These checks confirm consistency with the local model. The recordings still show the [pin damage discrepancies](Level455/README.md).
* During level 485 a screenshot request timed out before move 7. The driver resumed the same attempt from the verified sixth board and captured the missing image. No gameplay input was repeated. The QA process monitor reported no Unity errors, Android runtime errors or fatal native messages in 280 samples.
* [Android results by stage](AndroidResults.json) · [Restart and profile checks](DeviceChecks.json) · [Gesture logs and screenshots](AndroidEvidence.zip) · [Difficulty attempts](DifficultyTrials.zip) · [Power-up pair list](ComboTurns.csv)

The development APK used a separate profile with advertising and VK sign-in disabled. No store submission, release installation, backend validation or phone performance test was performed during this review.
