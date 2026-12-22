# Gameplay power-up portraits in build 413

Golden Heart 0.9.224 displays the gameplay idle artwork for Rocket, Bomb, Rainbow Orb, and Golden Seeker in the pre-level and retry modals, Shop cards, and Shop offer previews. The four portraits are lossless crops of the first frame from the same atlases the board uses. The shared `PreLevelAssets` registry points to the new sprites, so the existing selection, retry, and Shop item bindings still refer to the same power-up IDs. The Rainbow Orb loading tip also uses the shared artwork.

## Native Unity

Unity 2022.3.62f3 sampled the active board presentation and compared every authored RGBA pixel in the four idle crops. It verified that the pre-level and retry modals, Shop carousel and bundle previews display the correct sprites. The connected UI suite passed 6,528 checks across 150 rendered loading layouts and exercised launch failure and recovery.

- [Pre-level modal](Native/PreLevel.png), [Try Again modal](Native/TryAgain.png), and [Shop](Native/Shop.png)
- [Special offer preview](Native/ShopOffer.png) and [Mega offer preview](Native/ShopMegaOffer.png)
- [Rainbow Orb loading tip at 3× scale](Native/LoadingOrbTip3x.png) and [native test receipt](Native/LoadingChecks.json)

## Signed Android package

The build stages four new sprite PNGs and their Unity import settings, plus the revised shared registry. The package audit verified all 250 level assets and their order. The compiled IL2CPP binary, managed metadata, 98 restored gameplay textures, and all 42 power animation manifests matched signed build 412 byte for byte. Every visible pixel in the packaged menu images matched its authored crop.

Unity 6000.3.27f1 generated the player export. The cached Gradle dependencies were incomplete, so packaging combined the verified export with build 412’s unchanged Android app layer and updated the two version fields. The APK passed production signature, ARM64 and 16 KiB alignment checks. The intermediate Gradle export was removed after packaging.

- [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.224_413.apk)
- [Signing and package verification](Build.json)
- [Staged source and level audit](ChangedStagedInputs.json)
- [Packaged portrait, texture, and animation audit](PackagedPowerPortraits.json)
- [Android packaging audit](AndroidPackageRecovery.json)

## Installed Android verification

One LDPlayer instance upgraded from signed build 412 to 413 with both QA saves and preferences preserved. The installed build showed the four gameplay portraits in the pre-level modal, Shop cards, and offer details. Screenshot comparisons confirmed that the visible artwork on all three surfaces matched the idle-frame crops.

In level 202, the test confirmed all four selection marks before tapping Play. All four powers appeared on the board, each selected stock decreased by one, and the level opened with 18 moves. The Rocket and Bomb combination reduced the move counter to 17, consumed a Reservoir charge, and settled the board. The original QA saves and preferences were restored after the test.

- [Pre-level modal](Android/PreLevel.png), [all four selected](Android/SelectedStarters.png), and [starting board](Android/StartingPowerBoard.png)
- [Shop](Android/Shop.png), [offer preview](Android/ShopOffer.png), and [before-and-after comparison](Android/PowerPortraitComparison.webp)
- [Upgrade receipt](Android/Upgrade.json), [starting power checks](Android/PowerPortraitsAndroid.json), and [Rocket and Bomb test](Android/PowerComboAndroid.json)
