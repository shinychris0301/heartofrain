# Gameplay visual refresh

Golden Heart 0.9.214 (403) integrates the gameplay design tested in QA27 into the live 250-level campaign. The integration uses the approved board seams and four regular gem designs, the matching fragment sets, and the refreshed art and effects for Rocket, Bomb, Rain Seeker, Gold Seeker and Rainbow Swirl. Hammer, Axe, Ram and Atlas use the updated icons and effects on the board. [Artwork and importers](../../../Unity/Assets/HeartOfTheRain/Gameplay/Art/Refresh403) · [Board rendering](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs) · [Tool timing](../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterTimelinePure.cs)

The art and texture import settings were recovered against the QA27 hashes. Two booster source files had to be reconstructed from the supplied Golden Heart design sources and earlier QA recordings. The reconstruction preserves the tool contact times and inventory rules. Axe and Ram now leave straight trails along their paths, Hammer lands at its contact beat, and Atlas lifts into the page swirl. [Art binding receipt](ArtBindings.json)

Rainbow Swirl launches beams in sequence. Each tile begins breaking 100 ms after its beam arrives, independently of the other targets. The current level 101 sample records the first hit at 0.536 seconds and the last at 2.185 seconds on the effect clock. The final stars end at 2.432 seconds. [Level 101 timing](RainbowSwirlLevel101.json)

## Unity verification

Unity 2022.3.62f3 passed six single-power cases, 14 combination cases, six Rainbow Swirl timing cases and two Swirl visual checks. All four tools preserved the move counter and each spent one inventory item. The tile check measured all four regular gem sprites and confirmed the authored mipmaps and on-board scale. [Power cases](PowerAnimationNative.json) · [Tile import and size](TileRefreshNative.json) · [Swirl timing cases](RainbowSwirlImpactNative.json)

The refreshed power idle animation initially moved powers during Snap Bloom capture. Anchoring the capture pose and the start of the landing pose restored the tested handoffs, including two older saved boards. Native Unity replayed all 300 recorded routes across levels 151–250 and cleared each within its move budget. [Campaign route summary](UnityRouteSummary.json)

The Direct3D 11 Play Mode pass captured 20 frames of live power-up effects and checked all four tools on the GameplayScreen at 720 × 1600. It verified that the Rainbow Swirl ribbon shader advanced during playback. Atlas hit one texture-load timeout during the first batch of consecutive board reloads. A fresh Atlas run and the full graphics rerun both played the animation through to settlement. [Gameplay frames](GameplayFrames.webp)

## Signed Android build

The existing Unity 6 Android projection packaged an ARM64 release with the same signing certificate as build 402. Unity encountered a disk-space error at the final copy. The signed Gradle output passed signature, manifest and 16 KiB alignment checks and was moved within E: with its SHA-256 intact. The package audit found the exact payloads for all 250 levels and all 36 refreshed textures. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.214_403.apk) · [Build receipt](Build.json) · [Package audit](PackagedGameplayDesign.json)

Automatic approval blocked cleanup of the generated Gradle export. The intermediate directory remains on E: and the APK is in the release folder.

## Android gameplay smoke test

One LDPlayer guest upgraded directly from signed build 390 to signed build 403. The two cloned save files matched their original bytes after installation, and Home reopened at level 102. Normal-speed touch input fired the starter Rocket, shuffled with Atlas, moved a gem after the shuffle, and activated Rainbow Swirl. Atlas used one tool and kept the move counter at 22. Rocket and Rainbow Swirl each used one move, and all four actions settled. Settings opened and closed afterward. The smoke test recorded zero crashes, ANRs, Unity managed exceptions or shader errors. [Android opening](AndroidOpening.webp) · [Android effect frames](AndroidEffects.webp) · [Android test receipt](AndroidSmoke.json)
