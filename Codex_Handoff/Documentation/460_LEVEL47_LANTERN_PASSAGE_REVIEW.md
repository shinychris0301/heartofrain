# Level 47 Lantern Passage

Level 47 uses the local Lantern Passage with 20 moves and a central cutout. The opening replaces five preset Seekers with a locally authored ordinary-tile pattern. Players break through 32 two-hit crates, release 30 spirits from the Spirit Box bank and spread coverage to 40 more floor cells.

Floor coverage updates as contact effects reach each cell. The remaining Spirit Boxes retire when the last required spirit is collected, and new tiles enter through the top. The previous Level 47 definition remains recoverable by its saved hash.

Unity verified a 17-move clear with 3 moves left. The native checks covered obstacle stages, saved attempts and 2 GPU samples. 5 targeted regression suites passed. Automated completion confirms solvability. Player difficulty awaits manual playtesting.

The Phone run used Android input for the tap in the cutout and the first swipe. The checked route then cleared all three objectives at normal animation speed across 3791 audited frames. Retry passed and the separate preview was set to manual play.

The first Android test used a uniform refill height and a fixed objective ordering. The retest checks the authored entry height for each column and the order used by the Level 47 HUD. The first run is recorded in BuildA/DeviceChecks.json.

[Visual and test evidence](../../Verification/Evidence/GoldenHeart/Review460/Comparison.html)

APK `E:\HOTR_BuildTemp\Review460\GoldenHeart_GameplayReview460B.apk`

SHA-256 `2f6240cd1e118573b886939fea9c0526c65cf55019908c8f7032af327eb96c77`
