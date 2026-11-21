# Level 47 clearable soil

Lantern Passage now has 9 columns and 10 rows with 85 playable cells. The board uses an original stepped passage, staggered obstacle banks and ordinary opening tiles. It retains the 20-move budget and the goals of breaking 32 two-hit crates and releasing 30 spirits from 36 Spirit Boxes.

The floor objective now begins with 40 soil cells. Crates and Spirit Boxes protect the soil underneath while those obstacles occupy their cells. Reaching the spirit quota retires the box bank. Floor cells count individually when a match or power-up clears them, and visible clearing waits for the contacted box's exit. The game uses the existing soil art, HUD icon and debris. Refill still enters from the top of each active column.

Unity 2022.3.62f3 passed 641 checks, including the rendered board mask, soil mesh, cutout input, authored refill entries and the saved versions. The checked route completed all three objectives in 14 moves with six left, with no starting power-ups or inventory boosters. The 50-level saved-definition check and the prior Level 47 regression also passed.

The isolated Android preview passed on LDPlayer at 900 × 1600. An Android tap in the cutout left the board state intact, and the first Android swipe started the checked route. The normal-speed gameplay run completed all objectives and reset correctly on retry. The recorder audited 3,115 frames without a HUD, material, board-bounds or terrain mismatch. The physical phone was unavailable over ADB during this run.

Review 460 and older Level 47 saves resolve by exact hash. Server-bound attempts still use the published catalog definition. Automated solvability does not establish difficulty for players.

- [Android test APK](E:/HOTR_BuildTemp/Review461/GoldenHeart_GameplayReview461.apk)
- [Emulator opening](../../Verification/Evidence/GoldenHeart/Review461/LDPlayer/Opening.png)
- [Emulator clear and retry results](../../Verification/Evidence/GoldenHeart/Review461/LDPlayer/DeviceChecks.json)
- [Unity Level 47 results](../../Verification/Evidence/GoldenHeart/Review461/NativeChecks.json)
- [Saved-definition results](../../Verification/Evidence/GoldenHeart/Review461/VersionedLevels117.json)
