# Golden Heart 0.9.209 (398)

The Level 138 follow-up reproduced a separate freeze in successive Rocket playback. The correction passed the copied-board tests in Unity and on the realme in a separate QA package. [Rocket-chain investigation](../TurtlePowerStrike/SuccessiveRockets138/README.md)

The signed Android update includes the Chapter 3 Turtle fix. The playback worker now keeps the metadata it needs to launch a struck power-up during the roll and keep the follow-on activations in the same sequence. The Level 138 before-and-after replay used the same board and swipe on the realme Note 60x. [Turtle fix and phone recording](../TurtlePowerStrike/README.md#level-138-on-the-realme-note-60x)

The realme Note 60x on Android 16 upgraded in place from build 397. Both save files matched byte for byte before the first launch. The game opened on Home with 137 clears and Level 138 ready. Coins, stars, booster inventory and gift claims matched the pre-update profile. The startup check found zero fatal, Unity reference or shader errors. [Before installation](Physical/Before.json) · [Installed package and saves](Physical/Installed.json) · [Launch check](Physical/Launched.json) · [Phone screenshot](Physical/Launch.png)

The APK uses the established release signer and passed the ARM64 and 16 KB alignment checks. Unity built with zero errors and reported one warning about downloading Android SDK source lists. The build used the installed SDK. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.209_398.apk) · [Build receipt](Build.json)

The package audit matched all 150 level definitions to build 397. The Turtle worker was the only change among 1,982 staged asset inputs. Its source hash matches the fix used in the isolated Level 138 phone replay. The packaged ARM64 player matches the compiled build with the corrected geometry capture. [Campaign package audit](PackagedLevels.json) · [Compiled fix audit](PackagedGameplayFix.json)
