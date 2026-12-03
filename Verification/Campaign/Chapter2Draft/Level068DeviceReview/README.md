# Level 68 - Bronze Trellis

The 74-cell board has 19 moves and targets for 50 eggs, eight Rainlights, and 70 Rainwater cells. Two stacked 2 by 2 cabinets occupy the upper left. A five-column egg bank spans all ten rows, and the 12 opening gems occupy the lower-right strip. Four already-covered Rainwater cells start below the cabinets. [Level definition](../C02_L068.json) | [Level 67 approval](../Level067DeviceReview/Approval/OwnerApproval.json)

The review uses the current falling-egg sprites, colored Rainlight cabinet stages, and connected Rainwater from previous levels. The live and draft definitions match byte for byte. [Source inputs](SourceManifest.json) | [Review status](../ReviewProgress.json)

Unity 2022.3.62f3 passed 3,338 model checks, 32 background and main-thread animation comparisons, and 138,227 GameplayScreen checks. All 26 approved Level 67 checkpoints matched. The three Level 68 runs cleared in 18, 8 and 7 moves. The opening capture verified all 74 active placements and 16 inactive cells. Rendered samples verified egg falls after matches and power-ups, both lower refill entrances, Rainlight arrivals and Rainwater spread at contact. [Unity opening](Visual/GameplayScreen/Seed76789_FreshOpening.png) | [Power-hit egg fall](Visual/GameplayScreen/Seed176808_A2_EggFallsAfterPower.png) | [Rainwater at contact](Visual/GameplayScreen/Seed76789_A5_RainwaterAtContact.png) | [Unity evidence](Visual/GraphicsManifest.json)

The first graphics test helper had an ambiguous Motion type. Qualifying that type restored the graphics run on the exact same game source. [First test helper log](Visual/ScreenBeforeMotionAlias/Native.log)

Signed Android Build068A (version code 38) passed a normal cold start and 9,649 checks across 6,597 frames on the Android 14 emulator. All 33 real touch moves matched full Unity checkpoints. Each run cleared all 50 eggs, collected all eight Rainlights and covered all 70 remaining Rainwater cells. The app returned to the original 19-move opening. The isolated Android test uses Unity 6000.3.27f1, 32-bit Mono and OpenGL ES 3.1. [Android opening](Android/Build068A/Device/FinalManualOpeningOs.png) | [Android results](Android/Build068A/Device/Assessment.json) | [Device evidence](Android/Build068A/DeviceEvidenceManifest.json)

The owner approved Build068A and authorized Level 69. [Owner approval](Approval/OwnerApproval.json) [Review receipt](FinalReviewReceipt.json) | [Review status](../ReviewProgress.json)
