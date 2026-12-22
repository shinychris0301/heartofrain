# Golden Heart 0.9.225 (414)

This Android build packages the disappointed Dariya portrait in the Continue modal and the red End Level button. Unity 2022.3.62f3 previously verified both modals and their actions in English at 393 × 852 and Russian at 320 × 568. [Native captures and 187 Play Mode checks](../../Evidence/ContinuePortrait20261206/README.md)

## Signed package

The build stages the exact-tested runtime code, portrait, import settings, Continue prefab, and artwork registry. The package audit resolved the new Dariya sprite in both the registry and prefab, matched every visible portrait pixel to the source, and verified the End Level material binding. All 250 level assets and their order, four starting power-up portraits, 98 gameplay textures, and 42 power animation manifests match signed build 413.

The qualified Unity 6000.3.27f1 projection exported the updated Android player. The local Gradle cache lacked dependencies, so packaging reused build 413’s verified Android app layer with the new Unity export. The APK passed production signature, ARM64, and 16 KiB alignment checks. The intermediate Gradle export was removed after signing and hashing.

- [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.225_414.apk)
- [Build receipt](Build.json) and [staged inputs and levels](ChangedStagedInputs.json)
- [Packaged Continue and End Level audit](PackagedContinuePresentation.json)
- [Android package assembly audit](AndroidPackageRecovery.json)

## LDPlayer installation and smoke test

The single dedicated LDPlayer instance upgraded from signed build 413 to 414. The installed APK matched the signed artifact’s SHA-256, and the upgrade retained both original saves and preferences byte for byte.

The app restored an exhausted level 202 checkpoint recorded from 18 accepted Android touch inputs. Continue showed the new mid-torso Dariya portrait. The confirmation showed matching gold-rimmed buttons with green and red faces. Keep Playing returned to Continue at zero moves with five lives. End Level spent exactly one life and opened Try Again. The test recorded zero managed, native, rendering, or ANR errors and restored both original saves and preferences.

- [Continue portrait](Android/ContinuePortrait.png) and [End Level confirmation](Android/EndLevelConfirmation.png)
- [Upgrade receipt](Android/Upgrade.json), [Android test results](Android/ContinueAndroid.json), and [save restoration receipt](Android/RestoredAll.json)
