# Level 47 opening obstacles

The reference retry shows 32 crates and 40 spirit containers, with one container over each soil cell. Review 461 had 36 Spirit Boxes and four regular tiles over soil. The revised opening places Spirit Boxes on those four existing soil cells. Golden Heart uses its own stepped 9-column, 10-row board and obstacle artwork.

The player has 20 moves to break 32 crates, release 30 spirits and clear 40 soil cells. Collecting the final required spirit retires all 40 boxes. Soil counts toward its own objective and clears through a match or a power-up hit.

Unity passed 680 checks, including the one-box-per-soil-cell opening, the retirement timing, board boundaries, top-entry refill and exact checkpoint recovery. The checked route used all 20 moves and no inventory boosters. Player difficulty still needs manual playtesting. The 50-level saved-definition regression passed.

LDPlayer cleared the same route in 20 moves, retired all 40 boxes and restored the opening on retry. The 3,766 recorded frames showed no runtime errors or terrain mismatches.

The Review 461 board is archived by its exact hash, so attempts started with 36 Spirit Boxes still load that opening. The published app and server catalog use their existing definitions.

- [Android test APK](E:/HOTR_BuildTemp/Review462/GoldenHeart_GameplayReview462.apk)
- [Opening after retry](../../Verification/Evidence/GoldenHeart/Review462/LDPlayer/RetryOpening.png)
- [Emulator test results](../../Verification/Evidence/GoldenHeart/Review462/LDPlayer/DeviceChecks.json)
- [Unity Level 47 results](../../Verification/Evidence/GoldenHeart/Review462/NativeChecks.json)
- [Saved-definition results](../../Verification/Evidence/GoldenHeart/Review462/VersionedLevels117.json)
