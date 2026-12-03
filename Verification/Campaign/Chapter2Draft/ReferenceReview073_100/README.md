# Campaign review for levels 73–100

26 November 2026. The levels 74–100 artwork review updates the Knight, Sword Rack and sword in the garden palette. Prelevel screens now show the correct Knight and all five objectives on levels 75, 80 and 90. [Per-level openings and clears](../AssetReview074_100/Levels.md) · [Artwork and interaction checks](../AssetReview074_100/README.md)

The live Unity catalog and the review drafts use the recorded board masks, obstacle counts, footprints, orientations and move budgets for all 28 levels. The gallery pairs each recorded Match Villains opening with the corresponding 720 × 1600 Heart of the Rain GameplayScreen. On 27 November 2026 the owner approved levels 73–100. [Start at level 73](../Comparison.html#level73) · [Approved definitions and opening screenshots](../Approvals/Levels073-100.json) · [Owner review status](../ReviewProgress.json)

## Opening corrections

| Level | Change |
| --- | --- |
| 73 | The 86-cell board starts with 79 eggs, two upright three-hit Syrup Bottles and three horizontal Rockets in the middle channel. Tapping the center Rocket breaks both bottles and clears 16 eggs along their columns. The budget is 18 moves. |
| 75 | The source photo resolves three incorrectly transcribed colors in the upper-right corner. All 22 visible gems now keep their reference colors. |
| 77 | The 16 soil cells below the closed Rainlight cabinets start empty. The only opening regular tiles are the two alternating rows of Leaves and Water Drops above the gap. |
| 93 | The two rows of soil between the Sword Rack banks start empty. They remain playable and can receive pieces when paths open. |

Across the 28 boards, 532 visible ordinary colors match the recorded images. The palette uses Leaf, Heart, Sun and Water Drop. Another 39 ordinary positions are obscured by entry powers and use a deterministic fill. Level 79 uses the recorded frame before event powers land. The source audit checks the catalog slot, draft and live definition bytes, converted reference data, photo colors and earlier protected files. [Source audit](SourceAudit.json) · [Reference ledgers](../../Chapter2Reference/Layouts)

## Obstacle behavior and artwork

- Levels 74, 75, 79 and 80 use the approved Syrup Bottle durability lights, break effects and timed floor coverage. The new definitions opt in explicitly. Model tests load a partially damaged bottle from both versions and check that each applies its recorded timing rule on the final hit.
- Levels 75, 80, 85 and 100 use the Camera artwork and binding behavior introduced on level 70. Each Camera can warn a power-up and lock it on the next move. Breaking a Camera releases its own targets. When multiple Cameras compete for a power-up in the same phase, the game resolves them in stable actor order. The reference footage leaves that tie rule unresolved. [Camera observations](../Level070DeviceReview/CameraBindingReview/README.md)
- Levels 76, 78, 88, 90, 94 and 98 use the approved rolling Turtle, including its board, HUD and prelevel artwork. The ten Turtle anchors across those boards retain their source placements.
- A Sword Rack opens on its first hit and then releases its ten swords individually. Each sword now leaves from the shelf position that disappears, including the final sword. [Level 91 flight](SwordLaunch91.png) · [Recorded move and timing](SwordLaunch91.json)

## Verification

Unity 2022.3.62f3 rendered every opening through the live GameplayScreen. The capture report records the seed, board fingerprint, definition and image hashes, and artwork check per board. The model cleared all 28 levels within budget and cleared the two level 73 retries. All 319 accepted moves preserved the board and RNG state across checkpoint restoration. Level 73 cleared in 5, 7 and 5 moves. [Capture manifest](CaptureManifest.json) · [Model routes and results](../../Chapter2Reference/LateModelReview/NativeModel.json) · [Focused obstacle checks](../../Chapter2Reference/LateModelReview/NativeObstacles.json)

The isolated level 73 QA package ran on the Android 14 emulator using the project's Unity 6 Android projection. The opening matched the canonical Unity board. A tap on the center Rocket hit each bottle three times and discharged columns 3 and 5. The goal went from 79 eggs to 63 at discharge, then to 53 after cascades. The app was returned to the fresh opening for owner review. Device testing here covers the opening and that move on level 73. [Android opening](Android73/Opening.png) · [Settled first move](Android73/AfterTap.json) · [Installed package and check results](Android73/AndroidAssessment.json)

Two recorded attempts show level 95's 15-Leaf Safe quota followed by counters of 12 Hearts and 8 Suns. Both recordings hide the digits during the phase change, leaving the full later quotas unconfirmed. The first recording below shows the red counter at 59.375 seconds and the second shows yellow at 52.125 seconds. On level 89 the Bomb is visible as soon as the board appears at 96.5 seconds. That single attempt leaves its event entitlement uncertain. [Level 95 red transition](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_85827602-4eb7-487e-b9ea-31b104d5c8e7/Video/MV237_20261122T010445_230190900_0001.mp4) · [Level 95 yellow transition](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_ef1e9791-6c73-44a1-839a-23385835eaed/Video/MV237_20261122T233115_475625600_0001.mp4) · [Level 89 entry](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_c10aac06-1fbd-4a79-9bea-72f8afe1e831/Video/MV237_20261121T015554_706229500_0001.mp4)

Reference refill probabilities and human difficulty also remain unverified. Physical-device testing and RuStore submission are separate release steps. The hosted verifier still covers levels 1–50. [Approved levels 51–72](../Review051_072/README.md)

## Reproduce the review

From the repository root, run the source audit with the project Python environment. The graphics runner takes a fresh directory on E: and uses the canonical Unity project with graphics enabled. The model runner uses a separate E: workspace. Refresh the gallery after the reviewed manifests, screenshots and model results are in place.

```powershell
.\.venv\Scripts\python.exe -B Verification/Campaign/Chapter2Reference/verify_late_openings.py
& Verification/Campaign/Chapter2Draft/ReferenceReview073_100/Run-Capture.ps1 -OutputDirectory E:/HOTR_BuildTemp/Chapter2OpeningsRepeat -SwordLaunch
& Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1 -Output E:/HOTR_BuildTemp/Chapter2RouteRepeat
& Verification/Campaign/Chapter2Reference/LateModelReview/Run-Model.ps1 -Output E:/HOTR_BuildTemp/Chapter2RouteRepeat -Method HeartOfTheRain.Verification.LateReferenceModelReview.RunObstacles -LogName Obstacles.log
python3.14.exe -B Verification/Campaign/Chapter2Reference/build_review.py --late-review
```
