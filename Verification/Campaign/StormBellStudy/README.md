# Storm Bell and obstacle impact review

The Storm Bell review uses an original Unity editor fixture with two cabinets and a Rocket. The Linen Sprout captures use campaign level 261. The Pumpkin captures use the production level 352 opening with 44 intact Pumpkins. The capture manifest records the SHA-256 of the level loaded by GameplayScreen. [GameplayScreen captures](Effects/README.md) · [Capture manifest](Effects/Capture.json)

The Storm Bell uses an engraved teal cabinet and bronze and silver bell. Power and tool hits share the charge across its four cells. The first hit opens the doors, the next three light the bell from the clapper upward, and the fifth breaks the open housing into four riveted sections with attached brass rails and teal lining. The bell flies to a target, strikes one row and one column, and credits the goal once. A strike can release another charged bell. Golden Heart chooses the target using existing target priorities and the attempt seed. The source footage establishes the shape of the strike. The original game's target-selection formula is unknown. [Obstacle rules](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/StormBellRules.cs) · [Animation](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/StormBellPresentation.cs) · [Original artwork](../../../ArtSource/GoldenHeart/Chapter8/StormBell.png)

The Storm Bell's painted shutters travel apart when the cabinet opens. Its final fragments scatter outward from all four corners. The Linen Sprout scatters larger strips of wrapping on its final hit. Reduced motion uses three linen fragments instead of seven and eight cabinet fragments instead of twenty. [Linen Sprout presentation](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/LinenSproutPresentation.cs) · [Capture manifest](Effects/Capture.json)

## Verification

Unity 2022.3.62f3 passed the fixture's charge stages, immunity to ordinary matches, one hit per activation across the cabinet footprint, remote strike, chained release, goal collection, and checkpoint restore. The 27 frames came from the live GameplayScreen in standard or reduced motion. They include the cabinet breakup, the complete cross, and the two amber shell halves and stemmed crown separating from a Pumpkin. [Model fixture](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightObstacleReview.cs) · [Chapter 7 effects](../Chapter7/Effects/README.md)

The native campaign regression exercised all eight Color Vault phase boundaries across levels 360 and 370. Each case staged the production board one tile from payment, collected that tile with the Hammer, and compared the result with a restored checkpoint. The two doors on level 360 advanced independently and revealed four complete Storm Bells and 24 Coins. The level 370 chamber revealed 18 Knights, 17 Coins and one Coil in the recorded positions. [Regression](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightObstacleReview.cs)

All 50 levels from 301 through 350 passed the native opening, first move, and checkpoint checks on the standard seed and both retries. The catalog check confirmed the 350 ordered bindings. Android rendering remains unverified. [Chapter 7 checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSevenCampaignReview.cs)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/StormBellStudy/run_review.ps1 -Stage Model
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/StormBellStudy/run_review.ps1 -Stage Effects
./.venv/Scripts/python -B Verification/Campaign/StormBellStudy/package_effects.py
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Verify
```
