# Level 70 - Orchard Rafters

Build070F presents the Camera as a carved oak and brass instrument with a blue-glass lens. The current art, binding mechanic and installable test build are in the Level 70 review. [Build070F review](CameraBindingReview/ArtReview/README.md)

## Build070B review

The 88-cell board has 35 moves and targets for 36 reinforced crates, one Camera, and 56 Soil cells. The 32 opening gems fill the four upper rows. The crate banks ring the lower play area, and the 2 by 2 Camera sits at the bottom center. [Level definition](../C02_L070.json) | [Level 69 approval](../Level069DeviceReview/Approval/OwnerApproval.json)

The review uses the approved crate and Soil artwork and the project's four Camera stages. The live and draft definitions match byte for byte. [Source inputs](SourceManifest.json) | [Review status](../ReviewProgress.json)

Camera sprites now hold the correct previous stage briefly at each direct hit before showing the next stage. Its target updates once, when the collection flight arrives. The Camera goal icon now stays visible through late play, the collection flight and the clear. The presentation changes preserve all 44 raw turns, full checkpoints and compiled timelines. The before-fix screen shows an earlier Camera stage during a chained hit and an early, then negative target counter. A subsequent full replay exposed the disappearing target icon. The corrected screen passed all sampled stages and counter values with the target artwork present. [Icon retention baseline](Visual/BeforeCameraIconRetention/Verification.json) [Scoped source changes](Approved69SourceArchiveBindings.json) | [Original screen diagnostic](Visual/BeforeCameraHudFix/Verification.json) | [Corrected screen evidence](Visual/GraphicsManifest.json)

Unity 2022.3.62f3 passed 6,653 model checks, 31 background playback comparisons, and 146,695 GameplayScreen checks. All 30 approved Level 69 checkpoints matched. The opening verified all 88 placements, including the 16 empty lower cells. Three runs cleared in 28, 8 and 8 moves. Each used four accepted direct hits to retire the Camera, and the model retained its four-cell footprint until that last hit. Adjacent matches left its durability unchanged. The render tests verified 1,883 Camera stage samples, 615 Camera counter samples, and 4,714 Soil timing samples. I corrected the first model observer to use the live power plan's contact list. [Unity opening](Visual/GameplayScreen/Seed79047_FreshOpening.png) | [Model evidence](Native/NativeReceipt.json)

Signed Android Build070B (version code 41) passed a normal cold start and 16,668 checks across 9,596 frames on the Android 14 emulator. All 44 touch moves matched full Unity checkpoints. The runs cleared 36 crates, one Camera and 56 Soil cells each, with Camera stage images and target timing witnesses. The app returned to the original 35-move opening. This review verifies the game's four-hit Camera mechanic. Camera power-up capture and caging are open items. The isolated Android test uses Unity 6000.3.27f1, 32-bit Mono and OpenGL ES 3.1. [Android opening](Android/Build070B/Device/FinalManualOpeningOs.png) | [Android results](Android/Build070B/Device/Assessment.json) | [Device evidence](Android/Build070B/DeviceEvidenceManifest.json)

Eight closed generated intermediate files were compressed losslessly on E:. The exact isolated export was packaged through a verified Gradle workspace reuse. Both generated input trees and the prior signed installers were rehashed. [Storage receipt](StorageCompaction.jsonl) | [Gradle restoration](Android/Build070B/OverlayRestoration.json)

Level 70 awaits owner approval. [Review receipt](FinalReviewReceipt.json) | [Review status](../ReviewProgress.json)
