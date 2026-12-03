# Level 69 - Runoff Steps

The 81-cell board has 29 moves, 78 grass cells, and 52 concealed Pumpkins. Two vertical Rockets and one Bomb occupy the three authored cells in the center column. [Level definition](../C02_L069.json) | [Level 68 approval](../Level068DeviceReview/Approval/OwnerApproval.json)

The review uses the approved grass surface and full and lit lantern-style Pumpkin sprites. The live and draft definitions match byte for byte. [Source inputs](SourceManifest.json) | [Review status](../ReviewProgress.json)

The Level 69 renderer now starts each Pumpkin at the exact grass-removal contact, including Pumpkins revealed and cleared within a single chain. The animation worker also retains Level 69's falling-obstacle geometry. All 30 raw turns, full checkpoints and main-thread playback plans match the pre-fix baseline. The worker matches all 24 comparisons after the fix. [Scoped source changes](Approved68SourceArchiveBindings.json) | [Original Unity diagnostic](Visual/InitialTransientDiagnostic/Verification.json) | [Model results](Native/NativeReceipt.json)

Unity 2022.3.62f3 passed 3,409 model checks and 149,048 GameplayScreen checks, plus all 33 approved Level 68 checkpoints. The opening capture verified 81 placements. The corrected screen tests recorded 2,034 pre-contact samples, 3,465 post-contact samples and 65 samples of Pumpkins revealed and cleared in one animation phase. No premature or missing bodies were found. I added a missing goal-text function to the diagnostic helper before running the original comparison. [Unity opening](Visual/GameplayScreen/Seed77918_FreshOpening.png) | [Unity screen evidence](Visual/GraphicsManifest.json)

Signed Android Build069A (version code 39) passed a normal cold start and 9,615 checks across 7,311 frames on the Android 14 emulator. All 30 touch moves matched full Unity checkpoints. The three routes cleared in 8, 11 and 11 moves. Each revealed and cleared 52 Pumpkins and cleared all 78 grass cells. The app returned to the original 29-move opening. The isolated Android test uses Unity 6000.3.27f1, 32-bit Mono and OpenGL ES 3.1. [Android opening](Android/Build069A/Device/FinalManualOpeningOs.png) | [Android results](Android/Build069A/Device/Assessment.json) | [Device evidence](Android/Build069A/DeviceEvidenceManifest.json)

To fit the Android build on E:, 16 closed generated linker files were compressed losslessly. The isolated export was packaged through a verified Gradle workspace reuse, and both generated input trees were restored and rehashed. [Storage receipt](StorageCompaction.jsonl) | [Gradle restoration](Android/Build069A/OverlayRestoration.json)

The owner approved Build069A and authorized Level 70. [Owner approval](Approval/OwnerApproval.json) [Review receipt](FinalReviewReceipt.json) | [Review status](../ReviewProgress.json)
