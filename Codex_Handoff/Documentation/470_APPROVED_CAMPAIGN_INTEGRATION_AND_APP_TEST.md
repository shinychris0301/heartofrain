# Approved Levels 1–50 integration and app test

The owner completed review of the 50 updated levels. The main Unity app binds the approved campaign through PreLevelAssets, M48GameplayUIAssets and M48Chapter01Boards. The bound level IDs and content hashes match the 50 authored definitions in M47/Data/Levels. The normal direct-store build uses the bundled campaign for local attempts.

Eight redundant legacy archives were removed. Each matched the canonical Legacy117 level definition and graphics binding. Saved attempts still load their exact definitions by hash. The production build preflight now accepts the approved 8×11, 83-cell Level 45 board. The earlier release guard assumed 9 columns for every level.

## Unity gameplay and regression checks

- All 50 boards passed the opening, cell mask, palette, goal, obstacle sprite and checkpoint checks.
- Every level cleared all objectives on its reviewed route at the authored seed. The verifier uses normal model actions, including required free opening tools and guided swaps.
- The two automated policies ran 300 additional trials. There were 156 wins, 144 out-of-moves results and zero engine faults. These trials sample balance without measuring human difficulty.
- Campaign replay, general regression, saved definitions, historical graphics references, retry HUD artwork and Chapter Complete checks passed in Unity 2022.3.62f3.
- The full app Play Mode check used a transient profile to exercise Home, the launch modal, the board, pause and resume, retry, life settlement and fault recovery.

## Signed Android test

The first normal onboarding run exposed a removed Lantern tile reference in the practice boards. All three lessons now use the approved Leaf, Heart, Sun and Water Drop palette. The original guided cells still teach a three-tile match, creation of a Rocket, and activation of a Rocket. The corrected data passed 536 general Unity checks and the separate 11-case tutorial gesture suite.

LDPlayer opened all 50 levels on the final APK with no runtime errors or exceptions. The Android audit checked every board's dimensions, active mask, palette, objective images and numbers, visible board sprites and move count. It accepted 43 opening swaps and two power taps through the gameplay handlers and recorded the five guided openings. The specific free and guided commands also ran in the Unity route checks.

The normal launch passed the three practice lessons, visited Home, Journey, Rankings, Teams and Shop with actual Android taps, and opened Start Level. The first gameplay swipe spent exactly one of Level 1's 30 moves. The installed APK hash matched the final build. The app test used offline mode with provider operations disabled. Live ads, actual purchases and hosted social interactions require a connected test.

Backend checks used disposable E: test data. The broad run passed 1,098 cases, skipped one optional worker qualification, and reported two modules that required package-relative imports. Re-running those two modules in the package context passed all 39 cases they exposed.

## Catalog and server scope

The approved catalog matches the 50 Unity definition hashes. The checked-in backend default and the previously deployed catalog have their own version pins. Enabling the new catalog for authoritative server attempts needs a matching replay worker and support for the new opening commands. Existing attempts must keep their version. The new catalog is staged as a candidate for that coordinated release.

- [Detailed Unity 50-level report](../../Verification/Evidence/GoldenHeart/Review470/NativePlayerDiagnostics.json)
- [Per-level result table](../../Verification/Evidence/GoldenHeart/Review470/CampaignBoardResults.csv)
- [Signed full-app test APK](E:/HOTR_BuildTemp/Review470/GoldenHeart_CampaignReview470Complete.apk)
- [Android 50-level opening report](../../Verification/Evidence/GoldenHeart/Review470/LDPlayer/CampaignChecks.json)
- [Android player-flow report](../../Verification/Evidence/GoldenHeart/Review470/LDPlayer/FrontendChecks.json)
- [Tutorial gesture checks](../../Verification/Evidence/GoldenHeart/Review470/Tutorial/Report.json)
- [Unity suite results](../../Verification/Evidence/GoldenHeart/Review470/NativeProcesses.json)
- [Saved-definition checks](../../Verification/Evidence/GoldenHeart/Review470/VersionedLevels117.json)
- [Graphics guard checks](../../Verification/Evidence/GoldenHeart/Review470/GraphicsGuard117.json)
- [Full app Play Mode checks](../../Verification/Evidence/GoldenHeart/Review470/Play_Smoke.json)
- [Approved catalog candidate](../../Verification/Campaign/Approved470/LevelCatalog.json)
