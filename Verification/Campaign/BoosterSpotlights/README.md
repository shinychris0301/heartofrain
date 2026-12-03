# Free booster spotlights

| Level | Action | Bright target | Dimmed tiles |
| --- | --- | --- | ---: |
| 12 | Hammer | One crate in the middle of the top row | 81 |
| 17 | Ram | All nine tiles in the third row from the top | 81 |
| 22 | Axe | The nine playable tiles in the center column. The outline stops above the two garden gaps. | 80 |
| 29 | Atlas | The **Shuffle** button in the center of the board | 95 |

The owner approved the level 17 Ram spotlight on 27 November 2026. Manual review has moved to the level 22 Axe. [Axe aiming screen](L022-First-Aim.webp)

Build 365 adds a black overlay around the board and selected icon panel after the player taps a tool. The crate, row, column and Shuffle cues appear above it. [Updated selection and aiming screens](../BoosterSelection/README.md)

The row and column lessons show their illustrated explanation when the player selects the tool. A compact instruction then leaves the complete target line visible. The Atlas has a single confirmation step. Each aiming screen keeps the move counter, goals and controls readable. The board returns to normal brightness after the free action.

On the signed Android 14 emulator build, I played each lesson on first entry, confirmed a loss through Settings and played it again on Try Again. I tapped opposite ends of the Ram row and Axe column on the two visits. A tap in an adjacent row or column, in the garden below the Axe column, or on a tile beside the Atlas confirmation left the lesson active. All six successful uses restored the board's brightness with the original 30, 27 and 35 moves and zero owned tools. The Atlas changed the colors at 18 of 31 visible gem positions on first use and 19 on retry. [Android screenshots](AndroidSpotlights.jpg) · [Touch, brightness and inventory results](Android.json) · [Ram retry](L017-Retry-Aim.webp) · [Axe retry](L022-Retry-Aim.webp) · [Atlas retry](L029-Retry-Aim.webp)

Unity 2022.3.62f3 exercised the live Home → preview → gameplay → loss → retry flow. On first entry and retry it sampled the rendered shade at the center and near two corners of every grid position. The Ram and Axe accepted input along the whole lit line, including its ends. The Axe rejected the two spaces below its column. The Atlas accepted the Shuffle button, and taps elsewhere on the board kept the lesson active. Each free action worked with an empty inventory. All 26 campaign tutorial and retry cases passed, and the new aiming instructions fit in English, Spanish, French, German and Russian. [Unity results](NativeRetries.json) · [Ram](Unity017.webp) · [Axe](Unity022.webp) · [Atlas](Unity029.webp)

The shared shade projects the loaded board through the gameplay camera and draws over its active cells. The Ram and Axe use the same coordinates for the gold outline and touch detection. [Shared rendering and touch handling](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningRamTutorialGraphics425.cs) · [Hammer](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningHammerGuide418.cs) · [Ram](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningRamGuide424.cs) · [Axe](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningAxeGuide432.cs) · [Atlas](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningAtlasGuide441.cs) · [Unity regression checks](../PlayerReview001_100/PlayerCampaignReview.cs)

The existing Android release workspace built and signed Golden Heart 0.9.175 (364) with zero errors and zero warnings. Build 364 and build 363 contain byte-identical copies of all 100 level definitions and 453 packaged gameplay art assets. Five gameplay presentation scripts changed. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.175_364.apk) · [Signing receipt](Build.json) · [Packaged asset comparison](ReleaseCheck.json)

The Android check uses the separate `GoldenHeartBoosterLessons` emulator. Its three local profiles have 16, 21 and 28 prior first-clear transactions through the game's profile service. The device check opens each level through Home and sends Android touch events. [Profile setup](PrepareBoosterTutorialProfiles.cs) · [Android test](check_device.py)
