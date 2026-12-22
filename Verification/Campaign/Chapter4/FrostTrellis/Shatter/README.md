# Frost Trellis shatter

The fracture travels through connected panes from the point of impact. On smaller walls, each pane splits into two matching pieces that separate along the lit crack and fall with a brief turn. Short bronze offcuts come from the exposed rails. The large fragments pass behind surviving and refilling tiles. A small shard carries the collection motion to the HUD. [Motion comparison](Motion/Sequence.webp)

Nonfatal hits leave a smaller flash and chips. Deeper hits make that flash wider and shed more chips, and the final hit breaks the wall. The larger sheets use mostly fine chips with occasional pane fragments, keeping the revealed objectives readable. Reduced Motion shortens fragment travel and reduces chip density on smaller walls.

## Verification

Unity measured 270 milliseconds from the first to the last pane on level 198’s six-pane staircase and 670 milliseconds across level 169’s 85-pane chamber. The current capture verifies the paired pieces, steady scale, fading debris, the exposed rails, and the goal and payload timing. The focused run captured 23 stills and 71 motion samples. [Current native receipt](Motion/Native.json) · [Earlier wave evidence](Native.json)

The Chapter 4 model suite passed all 50 stages. The combined GameplayScreen run verified 40 frames across Frost Trellis, Blossom Reel, Watch Lantern, and related sequences. [Opening gallery](../../Gallery.html#level198)

Android QA build 11 ran both breaks at normal speed on one LDPlayer guest. Four Hammer hits on level 198 cleared the upper wall, lowered the Frost goal from 12 to 6, and left the lower wall intact. The opening Bomb on level 169 cleared 85 panes in one move and revealed 15 eggs, 15 pumpkins, 44 Knights, and 44 soil cells. [Level 198 before and after](Motion/Level198-Comparison.mp4) · [Level 169 Bomb shatter](Motion/L169-BombShatter.mp4) · [Current device receipt](Motion/Android.json)

## Runtime files

- The connected fracture order and presentation timing. [ChapterFourFrostWalls.cs](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourFrostWalls.cs) · [ChapterFourObstacles.cs](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourObstacles.cs)
- The fracture light, moving glass and bronze, and settling powder. [ChapterFourEffects.cs](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourEffects.cs) · [ChapterFourArtwork.cs](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourArtwork.cs)
- The shard that flies to the goal counter. [AdvancedObstaclePresentationPure.cs](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/AdvancedObstaclePresentationPure.cs)
- Reduced Motion wiring. [GameplayScreen.cs](../../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)
- The native timing, debris, and goal counter checks, along with the capture helper for optional follow-up frames. [ChapterFourEffectReview.cs](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourEffectReview.cs) · [ChapterFourSourceImpactReview.cs](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourSourceImpactReview.cs)
