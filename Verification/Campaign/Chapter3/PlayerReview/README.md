# Chapter 3 player review

The stage report gives each level a difficulty rating, the objective that shaped the attempt, a settled Unity screenshot and the result on signed Android. The opening gallery pairs each authored board with its Match Villains source. [Difficulty by level](Difficulty.md) · [Compare openings](../Gallery.html) · [Tutorials and retries](Tutorials.md)

The first signed run used build 378. On build 379, the full personal input journal and all 50 winning routes were exercised again after the top-first mud fix. Build 380 uses those same board rules and corrects the Hammer, Axe and Ram impact on exposed mud. The final difficulty table uses the updated mud counts. [Removal order throughout the campaign](../../ObstacleLayers/README.md) · [Final journal](../../ObstacleLayers/Personal379.json) · [Current winning routes](../../ObstacleLayers/Clears.json)

## Gameplay fix

Level 134 could run out of legal moves immediately after the player made a TNT and tapped it. The board still had 24 moves left. Fixed Knights issued by ordinary refill had blocked all three open entrances. Build 378 delivers the finite reserve inside struck Knight cells, keeps the goal synchronized with the visible and reserve counts and preserves the refill lanes. The original two gestures are covered by a save-and-restore regression. [Reproduction, fix and captures](Level134/README.md)

## How the stages were played

- **Personal attempts.** I selected turns on all 50 authored openings through the native Unity board console. I could see the pieces, goals and currently legal moves. I used no inventory boosters or extra moves. A separate Unity process replayed the journal, and the rendered GameplayScreen exercised the same player tap and swap handlers, checking the final board fingerprint. [Move journal](ManualResults.json) · [Rendered outcomes](RenderedGameplay.json)
- **Clearability.** A separate set of recorded routes cleared all 50 stages in the rendered game, using 652 accepted board moves on build 378 and 658 on build 379. The level 123 clear spent all 18 moves, level 124 spent 22 of 23, and level 140 spent 25 of 26. [Current winning routes](../Replays) · [Build 378 screens](RenderedGameplay.json) · [Build 379 winning runs and build 380 personal screens](../../ObstacleLayers/RenderedGameplay.json)
- **Seed variation.** Each stage ran on three seeds with a move selector that used the current visible board. The 150 attempts produced 27 wins on build 378. Repeating the same sampling on the final board rules produced 29 wins and 121 instances of normal move exhaustion. The level 145 guide also ran with all 16 starting-booster selections on each seed. [Build 378 seed and tutorial checks](AttemptChecks.json) · [Final rules](../../ObstacleLayers/AttemptChecks.json)
- **Signed Android.** One Android 14 LDPlayer instance ran the release-signed app at 900 × 1600. Actual Android taps and swipes went through the touch recognizer. The driver checked the visible move counter and tile colors between gestures and read the saved result, wallet and booster inventory for each completed attempt. After a loss, the next level used a staged QA unlock. The Android last-input captures can include the final collection animation. [Stage records](Android/Summary.json) · [Objective HUD comparison](HUDChecks.json)

The signed build 378 pass used 1,113 board gestures across 50 regular attempts and finished with ten wins and 40 settled losses. Four additional loss-and-retry runs exercised the introductory cards. After a separate 11-move level 150 clear, Home granted 1,000 coins and three of each of the eight boosters. [Tutorials](Tutorials.md) · [Level 150 clear](Android/Stages/L150-clear.json) · [Chapter 3 reward receipt](Android/Chapter3Completion.json)

The signed build 380 pass targeted all ten cover types found over mud. I also played a fresh 19-move Android attempt on level 143 directly from its screenshots. It ended in a settled loss with one life deducted and the retry preview available. [Signed layer checks](../../ObstacleLayers/README.md) · [Level 143 hands-on record](../../ObstacleLayers/Android/HandsOn143.json) · [Final signed package](../../Release380/Build.json)

## Obstacles and artwork

| Introduction | Observed player interaction |
| --- | --- |
| 101 · Rain Coil | The third eligible contact releases pink Volts. Collecting a Volt advances the goal. The source and destination remain readable during the flight. |
| 121 · Seed Launcher | All four cells share one four-hit charge. The ripe Launcher fires pods, affects the receiving cells and frees its footprint. |
| 141 · Kingfisher Sculpture | Three direct hits chip the sandstone. The final hit releases a kingfisher toward its goal. |
| 145 · Jewel Locker | Direct power hits release jewels. A shining Locker also sends out a Golden Seeker. The two guided Rockets demonstrate both interactions. |

I compared all 50 opening masks, budgets, goal counts and visible obstacle placements with the retained opening frames and placement ledger. I also reviewed the native motion sequences and original footage for the four introductions. The app uses its own painted obstacle sprites and material fragments. The reference exposes 1,042 regular tiles and obscures 106. Those hidden colors and some underlying soil cells are inferred. The footage also leaves the exact Knight reserve order, refill weights, pod targets and Locker shine selection unspecified. [Per-level source checks](ReferenceChecks.json) · [Source map](../Sources.json) · [Effects alongside the reference](../Effects/Review.html)

## Build and verification files

Because ordinary refill is shared with the earlier chapters, I replayed the original 1,170 Android gestures for levels 1–100 against the updated Unity model and playback compiler. All 100 cleared with their recorded counters. The signed package also retains the earlier 100 level hashes and asset GUIDs. [Earlier campaign regression](../../Release378/EarlierCampaignRegression.json)

The level 134 change is in the M46 refill model and the M48 obstacle implementation. The campaign-wide layer order and exposed-mud impact changes are recorded in the combined-obstacle review. The updated level 134 route, native regression, and Android input driver record and exercise the repaired behavior. The canonical Unity project uses 2022.3.62f3. The release APK uses the existing Android build projection and signing certificate. The package check covers all 150 level assets, 461 textures and 41 audio assets. The upgrade from build 377 to 378 preserved both QA save files byte for byte. [Refill](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/ReferenceEggReserve.cs) · [Obstacle contacts](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeObstacles.cs) · [Native regression](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterThreeReview.cs) · [Android driver](play_android.py) · [Build and digest](../../Release378/Build.json) · [Packaged levels](../../Release378/PackagedLevels.json) · [Packaged textures](../../Release378/PackagedArtwork.json) · [Packaged audio](../../Release378/PackagedAudio.json) · [Upgrade receipt](Android/Upgrade378.json)
