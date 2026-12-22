# Golden Heart 0.9.220 (409) release verification

## Android campaign and goal-counter fix

All 50 levels from 201 through 250 cleared on signed build 408 through the game's Home and Play flow on one Android QA instance. The runs used 749 accepted touchscreen moves and no selected starting boosters. Five boards used their last move. The Chapter 5 chest awarded 1,000 coins and three of each tool and starting booster once and retained the grant through a cold launch. The archived results cover the openings, per-level difficulty, timed obstacle samples, and the level 225 and 241 replays. [Campaign results](../Release408/Chapter5Android/GameplayResults.md) · [Finale and cold launch](../Release408/Chapter5Android/Chapter5Finale.json)

The signed recordings exposed duplicate Sculpture and Launcher goal updates. Level 249 briefly displayed −3, and level 250 briefly displayed −1. The updated presentation credits these two objectives once, when the corresponding collection flight reaches the goal counter. Unity 2022.3.62f3 replayed the same level 249 and 250 seeds and input routes. All 13,603 corrected goal-count samples matched the recorded arrivals, including zero remaining after the last collection. The normal Crate timing and excess-removal controls also passed. [Recorded defect, code change, and native regression](GoalFlightHud/README.md)

The signed 409 Android replays cleared level 249 in 13 of 22 moves and level 250 in 14 of 22. In the recordings, all six Sculpture arrivals reduced the displayed goal exactly once. The Launcher counter still read one in the incoming-flight frame and changed to a completion check at the first gold arrival flash. It remained complete through the final cascade. Neither replay logged a monitored exception, crash, rendering error, or ANR. [Level 249 receipt](Chapter5Android/L249.json) · [Level 250 receipt](Chapter5Android/L250.json) · [Sculpture frames](GoalFlightHud/L249-SculptureCounter409.webp) · [Launcher frames](GoalFlightHud/L250-LauncherCounter409.webp)

The signed build also verified the objective art and first accepted move on levels 201, 231 and 235. The original QA guest files matched after the in-place update and were restored after the replay fixtures. [Final Android checks](Features/Chapter5Smoke.json) · [QA save restoration](Campaign/RestoredSlot2.json)

Recorded River Fish, Snap Bloom, Briar Plate, and vault interactions followed their expected in-game event order. The reference materials support the compared stages and outcomes. Exact frame timing between the two games remains unverified. [Android timing and reference comparison](../Release408/Features/Chapter5/Timing/ReferenceOrder.md)

## Signed package

The production-signed arm64 APK is 292,275,456 bytes and passed 16 KB alignment. SHA-256 is `71530f8ecdf7918d82fbc984ea1788843eb173c8d0ffd1999266fbda2a5263fe`. The audit verified all 250 packaged level definitions and the compiled goal-counter change. The first build ran out of Windows commit memory during Gradle packaging. The retry completed with zero Unity warnings and errors, and its temporary Gradle export was removed after APK verification. [Signed APK](../../../Release/RuStore/Upload/0.9.220-409/GoldenHeart_0.9.220_409.apk) · [Local RuStore bundle](../../../Release/RuStore/Upload/0.9.220-409.zip) · [Package receipt](Build.json) · [Upgrade compatibility](UpgradeCompatibility.json) · [Build recovery](NativeBuildRecovery.json)

## Physical Android installation

The realme Note 60x running Android 16 upgraded in place from build 408 to 409. The installed APK matched the signed release hash and both save files matched byte for byte before launch. The app opened in the foreground on Home at level 50, with the same saved progression, currency, and inventory. The game process had already closed before installation. Its normal startup recovery settled the prior unsaved attempt as interrupted and the life count changed from five to four. [Installation](Phone/Installed.json) · [Foreground launch](Phone/Launch.json) · [Interrupted attempt recovery](Phone/InterruptedRecovery.json)
