# Golden Heart 0.9.223 (412) visual restoration

The four regular tiles and the power-up artwork use the original Golden Heart build 402 assets from source snapshot `4868734d`. All 11 restored sprites retain their archived PNG data and Unity metadata. The live board uses the original scales and pivots, and the tutorial, pre-level and retry dialogs, Shop, loading tips, and shared reward portraits use the corresponding restored artwork. [Artwork and catalog source audit](SpriteRestorationStatic.json)

The renderer uses the original tile breakup frames and the original power-up creation, resting, flight, combination and Orb beam effects. Those visuals run on the current match, hit, and chain events. The active palette still uses Leaf, Heart, Sun and Water Drop, and the current compilation stages this art alongside the 250-level campaign. [Renderer changes](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [Android staging](../../../Release/RuStore/BuildCampaignUpdate.py)

## Native gameplay verification

Unity 2022.3.62f3 matched build 411’s opening and settled checkpoints and impact and contact timing across 22 model scenarios. Nine corresponding commands on the live Direct3D 11 GameplayScreen reached the expected model outcomes. The sampled frames show the original tile breakup clips, the legacy power-up animations, and the original Orb link and traveling packet. The 36 captured frames were hashed, and 12 representative frames are included here. [Model and graphics comparison](Native/Restore402Comparison.json) · [Capture receipt](Native/GameplayCaptures.json)

| What the player sees | Live Unity capture |
| --- | --- |
| Four regular tiles | [Level 151 opening](Native/tile-match-Opening.png) · [Match breakup](Native/tile-match-Active.png) |
| Rocket and Bomb | [Horizontal Rocket](Native/rocket-horizontal-Active.png) · [Vertical Rocket](Native/rocket-vertical-Active.png) · [Bomb](Native/bomb-Active.png) |
| Seekers and Orb | [Rain Seeker](Native/rain-seeker-Active.png) · [Golden Seeker](Native/golden-seeker-Active.png) · [Orb](Native/orb-color-swap-Active.png) |
| Combined powers | [Rocket + Bomb](Native/rocket-bomb-Active.png) · [Orb + Rain Seeker](Native/orb-rain-Active.png) |

The 300 stored routes for levels 151–250 cleared within their move budgets in the native model replay. The loading and connected Play flow passed 6,428 checks across 150 scenarios, and the reward suite passed 5,783 checks. The first-start suite passed 29 checks, including the original vertical Rocket creation and idle clips and the horizontal Rocket in the Clear lesson. [Campaign route results](Native/ChapterRoutes.json) · [Loading and Play](Native/LoadingChecks.json) · [Reward checks](Native/RewardChecks.json) · [Tutorial results](Native/TutorialChecks.json)

[Native pre-level](Native/PreLevel.png) · [Native Shop](Native/Shop.png) · [Native tutorial](Native/TutorialRocket.png) · [Native loading screen](Native/LoadingTip1.png)

## Signed Android package

Unity exported the approved player, but Gradle stalled on dependency metadata and the offline cache lacked required Android artifacts. The signed build was assembled from the fresh Unity export and the verified Android app layer from build 411. The Android Java bytecode, resources, and SDK libraries match 411 byte for byte. The manifest differs only in the two version fields. The package uses the production certificate and passed the 16 KiB alignment and ARM64 load-segment checks. The generated Gradle export was removed after verification. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.223_412.apk) · [Build receipt](Build.json) · [Package recovery audit](AndroidPackageRecovery.json)

The package audit matched all 250 level assets and their ordered board pointers to build 411. It also matched 98 original Android texture objects to signed build 402 byte for byte, covering the 11 restored sprites, 40 tile breakup frames, 42 power atlases, and five other effect textures. [Level and staging audit](ChangedStagedInputs.json) · [Original texture audit](RestoredTextures.json)

## Installed Android verification

The exact signed APK upgraded one dedicated LDPlayer instance from build 411. Both save files and PlayerPrefs matched before launch. The restored artwork appeared in pre-level, Shop and its offer preview, the Match tutorial, loading, and the live board. The tutorial accepted a touchscreen swipe and the loader opened Level 151. Regular matches on levels 151 and 202 each spent one move and settled. The monitored logs recorded no managed exceptions, native crashes, rendering errors or ANRs. The original guest save files and preferences were restored afterward. [Android results](Android/AndroidPresentation.json) · [Four-screen comparison](Android/AndroidScreenComparison.webp) · [Level 202 match recording](Android/L202-FirstMove.mp4)

A separate Level 202 run selected the two starting powers through pre-level and activated their Rocket + Bomb combination with a touchscreen swipe. The action spent one move, settled at 17 moves and logged no monitored runtime errors. The board uses the original animation atlas for the resting powers and the combination. The current menus display standalone portraits from the build 402 artwork. [Combination receipt](Android/PowerCombo.json) · [Android combination recording](Android/PowerCombo-RocketBomb.mp4)
