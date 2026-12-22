# Chapter 7 Android touch checks

On 10 December 2026, the Unity 2022.3.62f3 gameplay build ran on a single Android 14 LDPlayer guest, slot 1, at 900 × 1600. Each run opened a disposable profile on Home, tapped through the level preview and entered GameplayScreen. The verifier compared the opening move budget, playable-cell count and goal counters with the level definition. Each touchscreen gesture then advanced the turn, spent one move and changed the board fingerprint. The guest was shut down after the four runs. [Device, package and installed APK hash](Device.json)

| Level | Playable cells | Moves before and after the gestures | Android screenshots | Input record |
| --- | ---: | --- | --- | --- |
| 301 | 86 | 30 → 29 → 28 | [Opening](Level301-opening.webp) · [After two moves](Level301-after.webp) | [Level 301](Level301.json) |
| 305 | 91 | 32 → 31 → 30 | [Opening](Level305-opening.webp) · [After both guided swipes](Level305-after.webp) | [Level 305](Level305.json) |
| 330 | 93 | 21 → 20 | [Opening](Level330-opening.webp) · [After one move](Level330-after.webp) | [Level 330](Level330.json) |
| 350 | 88 | 16 → 15 | [Opening](Level350-opening.webp) · [After one move](Level350-after.webp) | [Level 350](Level350.json) |

On level 305 the horizontal swipe cleared three Soil cells. The vertical swipe cleared two more, bringing the goal from 70 to 67 to 65, as in the reference tutorial. On level 350 the first move exposed the generated Petal goal. [Tutorial footage observation](../../../Evidence/MatchVillains237/Derived/L305_A1_ResumeCheckpoint/Observation.json)

The debug-signed package uses the separate application ID `com.heartoftherain.chapter7review` and its own save. The QA packaging omits the optional VK sign-in dependency and disables ads. All eight Home chapter illustrations resolved to their Sprite and Texture2D inside the installed APK, including the Chapter 8 story unlocked after level 350. [Local gameplay QA APK](../../../../.verification-cache/Chapter7/AndroidBuild/GoldenHeart-Chapter7-Smoke.apk) · [Packaged artwork](PackagedStoryArtwork.json) · [Existing signed RuStore build 422](../../Release422/README.md)

After packaging, the APK hash matched the installed base APK and the temporary Gradle export was removed. The shared SDK points to its pre-export E: path. The shared Gradle selection was restored from the project's recorded E: release-toolchain configuration. [Recorded Android tool paths](../../Chapter2Draft/Level073DeviceReview/Android/Build073A/AndroidToolPreferencesAfter.json)
