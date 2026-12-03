# Level 57 · Willow Lantern Court

Level 57 is installed and ready for review on LDPlayer. Willow Lantern Court is an original Heart of the Rain board with 66 active cells and 28 moves. Open the two cabinets and collect eight rainlights, release nine spirits from five Spirit Boxes, and clear thirteen falling eggs.

A four-Leaf swap above the cabinets is designed to open both doors and create a power-up. The recessed bottom step puts the cabinets next to each other and gives the falling eggs a route toward the lower cells.

The original layout, starting colors, obstacle placement and move budget are defined in the live and draft level JSON files. They use the approved cabinet, Spirit Box and egg artwork and the existing Level 57 asset GUID. The opening contains no starting power-ups.

Canonical Unity 2022 passed 389 model checks and 3,762 GameplayScreen checks. The first match opened both doors without collecting lights. The captures show the door transition, the settled open cabinets and an egg in motion. An initial capture setup blocked replay after saving the opening. The corrected capture completed all three routes.

Build057A (code 18) passed 5,344 checks across 4,332 audited frames on LDPlayer running Android 14. All 15 settled checkpoints matched Unity and all three routes cleared in five moves each. The run covered both retry seeds, rejected input, 18 egg falls, 39 power-up hits on obstacles and 15 renderer witnesses. The installed APK hash matched the build receipt, and the fresh opening passed all 40 tile color checks. The app is open at turn zero with 28 moves.

The routes use solver lookahead. Human difficulty and physical handset testing remain open. Level 56 is approved. Level 58 follows after approval of Level 57.

[Gameplay screenshots](Comparison.html) · [Design record](Authoring.json) · [Live definition](../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L057.json) · [Source inputs](SourceManifest.json) · [Review status](../ReviewProgress.json) · [Level 56 approval](../Level056DeviceReview/Approval/OwnerApproval.json)

[Unity opening](Visual/GameplayScreenAfterReplayGuardCorrection/Seed172957_Opening.png) · [Cabinet door transition](Visual/GameplayScreenAfterReplayGuardCorrection/Seed172957_FirstSourceDoorsOpen.png) · [Falling egg](Visual/GameplayScreenAfterReplayGuardCorrection/Seed172957_MovingEgg_57.png) · [Native model results](Native/Verification.json) · [GameplayScreen results](Visual/GameplayScreenAfterReplayGuardCorrection/Verification.json)

[Installed opening](../ReferenceParity/Android/Build057A/Device/FinalManualOpeningOs.png) · [Android test results](../ReferenceParity/Android/Build057A/Device/Assessment.json) · [Gameplay recording](../ReferenceParity/Android/Build057A/Device/Routes.mp4) · [Final review receipt](FinalReviewReceipt.json)
