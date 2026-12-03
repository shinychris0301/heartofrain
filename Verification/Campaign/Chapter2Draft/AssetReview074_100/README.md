# Gameplay and artwork review for levels 74–100

The level index shows each playable opening, its objectives, its move budget and the clear lengths for the authored opening and both retries. The gallery places the recorded Match Villains board beside the Unity GameplayScreen. [Level index and screenshots](Levels.md) · [Side-by-side gallery](../Comparison.html#level74)

## Artwork and prelevel corrections

| Feature | Change | Gameplay evidence |
| --- | --- | --- |
| Knight, introduced on level 81 | Teal enamel, a brass leaf crest and rain-drop rivets give the helmet the same finish as the garden fittings. The opening, goal HUD, prelevel objective and lesson all use the same Knight. Previously the prelevel showed the old Iron Seal. | [Level 81 opening](../Screenshots/Level81.png) · [Prelevel](PreLevel81.png) · [Knight lesson](Introduction81.png) |
| Sword Rack, introduced on level 91 | Walnut and patinated brass frame the cabinet. The closed doors carry a crossed-sword relief. When they open, the game draws ten individual swords in two rows. Each sword starts its collection flight at the size and position it occupied on its shelf. | [Level 91 opening](../Screenshots/Level91.png) · [Rack lesson](Introduction91.png) · [Full shelf](../ReferenceReview073_100/SwordShelf91.png) · [Collection flight](../ReferenceReview073_100/SwordLaunch91.png) |
| Five-objective boards | The prelevel now displays the fifth objective and its count on levels 75, 80 and 90. Their fifth objectives are rainwater coverage, a Syrup Bottle and soil respectively. The same shared correction also exposes the fifth objective on the previously approved level 60. | [Level 75 prelevel](PreLevel75.png) · [Actual HUD and prelevel bindings on every level](VisualAudit.json) |

The four redesigned textures retain their Unity resource names, import settings and GUIDs. Other obstacle families use the existing Heart of the Rain artwork. The audit checks the sprites and meshes on the real board, the ordinary tile palette, and each goal icon and count on both screens. The selected introductions were also captured from the running game. [Art manifest](../../Chapter2Reference/ArtManifest.json) · [Visual evidence and hashes](VisualEvidence.json)

## Obstacle interactions

The focused Unity checks exercise all 287 Knight placements and all 48 racks across the reviewed openings. Ordinary adjacent matches leave a Knight in place. Power-up hits can remove it. The rack's first hit opens the doors and its subsequent hits release ten individual swords. On level 95, the Safe advances through three colored locks and exposes the 25 collectible coins. The tests also exercise Camera warnings, locks and releases, rolling Turtles, Syrup Bottle hits and discharge, and the two exposed soil bands on levels 77 and 93. [Focused model checks](GameplayContacts.json) · [Level 95 opening](../Screenshots/Level95.png)

On level 98, falling eggs could leave the surviving gems too far apart to form a legal swap. The former first retry reached “No legal moves” after three moves, with 20 still available. When ordinary color reshuffling fails, the level now exchanges existing movable eggs and gems within a connected area, preserving piece identities, egg supply, goals and the move budget. The same third move now leaves the board playable, and the next swap spends exactly one move. In the same sample of 256 attempt seeds, unavoidable dead ends during the first eight turns fell from 22 to zero. A separate search through all 23 moves on the former seed found no unaided clear. The first configured retry uses seed 198278 and clears in 20 moves. The authored opening and second retry keep their original seeds and clear in 23 and 22 moves. [Former retry](Retry98Before.json) · [Exhaustive move-budget check](Retry98Budget.json) · [Before the fix](AttemptSeeds98Before.json) · [After the fix](AttemptSeeds98After.json) · [Contact and retry checks](GameplayContacts.json)

## Evidence and scope

The canonical graphics and model runs use Unity 2022.3.62f3. The GameplayScreen captures are 720 × 1600. The prelevel audit checks 84 HUD/prelevel goal pairs and the objective-slot layout at compact portrait and landscape sizes. All 81 routes cleared every goal using ordinary swaps and power taps without inventory. The 876 moves and 81 openings passed 957 checkpoint and refill-RNG restoration checks. [Capture manifest](../ReferenceReview073_100/CaptureManifest.json) · [Results by seed](GameplayResults.json) · [Replays](GameplayReplays.json)

The local profile also passed 81 progression checks through completion of level 100, including saved-profile recovery and once-only reward settlement. [Native progression result](Progression.json)

The Android 14 emulator cleared all 27 authored openings in 302 OS taps and swipes on the isolated OpenGL ES diagnostic player. Level 98's replacement retry also cleared in 20 of 23 moves. Every move matched its canonical Unity replay fingerprint, and each run ended with zero remaining objectives. Automation accelerated animation playback. The Android screenshots came directly from the emulator. [Package and results](Android/DeviceResults.json) · [Touch records](Android/TouchRecords.json) · [Knight on Android](Android/Level81.png) · [Sword Racks on Android](Android/Level91.png)

The recordings establish the board layouts and visible mechanics. Level 89's starting Bomb is visible at entry, but the recording leaves its event entitlement unresolved. Level 95's later lock counters first appear as 12 Hearts and 8 Suns after the transition obscures their digits. Human difficulty, physical-device performance, hosted verification of Chapter 2 and RuStore release are separate from this gameplay review. [Recorded evidence](../ReferenceReview073_100/README.md) · [Owner review status](../ReviewProgress.json)

## Changed game files

- The four replacement PNGs share an import directory. The board renderer and collection animation use the same shelf scale. [Obstacle textures](../../../../Unity/Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles) · [Board rendering](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTwoReferencePresentation.cs) · [Collection rendering](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/AdvancedObstaclePresentationPure.cs)
- The prelevel resolves the Knight objective for Chapter 2 and lays out every authored target. [Asset selection](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelAssets.cs) · [Layout](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelLayout.cs) · [Modal](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelModal.cs)
- The live board falls back to a local egg-and-gem reshuffle after its ordinary shuffle fails on level 98. Its first retry seed is stored in the live level and matching draft. [Board model](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [Egg supply and reshuffle](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/ReferenceEggReserve.cs) · [Live level 98](../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L098.json) · [Review draft](../C02_L098.json)

## Repeat the checks

Run from the repository root with the canonical editor available. Supply a fresh E: path for graphics. The graphics runner stages the verification helpers for the duration of the capture.

```powershell
& Verification/Campaign/Chapter2Draft/ReferenceReview073_100/Run-Capture.ps1 -OutputDirectory E:/HOTR_BuildTemp/AssetReviewRepeat -AssetReview -SwordLaunch
& Verification/Campaign/Chapter2Draft/AssetReview074_100/Run-Gameplay.ps1 -Output E:/HOTR_BuildTemp/AssetModelRepeat
& Verification/Campaign/Chapter2Draft/AssetReview074_100/Run-Gameplay.ps1 -Output E:/HOTR_BuildTemp/AssetModelRepeat -Focused
& Verification/Campaign/Chapter2Draft/AssetReview074_100/Run-Gameplay.ps1 -Output E:/HOTR_BuildTemp/AssetModelRepeat -AttemptSeeds
python3.14.exe -B Verification/Campaign/Chapter2Draft/AssetReview074_100/build_index.py
```
