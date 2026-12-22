# Blossom Reel

The brass winding block stays in place. A qualifying contact draws the flower head one cell closer and compresses the carved spring behind it. The final compression sends petals, leaves, and wood fragments down the lane. The moving front can charge a permanent Coil and continue past it. Petal beds form only on eligible cells, and the goal counts the beds currently on the board. [Gameplay rules](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourObstacles.cs) · [Artwork](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourArtwork.cs)

| Unity GameplayScreen frame | Observation |
| --- | --- |
| [Intact](Reel-FullSpindle.webp) | The fixed brass block, spring, and movable flower head are individually visible. |
| [First impact](Reel-TipRetracts.webp) | One Hammer contact retracts the head by one cell and throws wood splinters from the contact. |
| [Three lanes discharge](Reel-LessonWave.webp) | The tutorial match triggers three reels. Flowers, fragments, and the forming floor beds are visible at different points along the lanes. |
| [Settled](Reel-LessonSettled.webp) | The board shows 39 moves, 24 crates, and 24 petals. Native pixel checks confirmed all 24 floor beds. |

The level 182 reference shows the top three producers releasing after the first guided swipe. The settled frame reads 39 moves, 24 crates, and 24 floor patches. The next yellow match shortens the head on the middle row by one cell. At level 181, the visible floor-patch count matches the HUD before and after the last producers disappear. Those sequences establish separate winding, discharge, and floor collection states. Each power's exact contact behavior outside the observed actions remains qualified. [Level 182 action record](../../../../Evidence/MatchVillains237/Derived/Campaign101_200/Level182TutorialAndManualOpening.json) · [Discharge at 11.25 seconds](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_2b95c7ac-0a9f-42b2-8eee-82323e6a0a48/Video/MV237_20261130T140215_832756700_0002.mp4#t=11.25) · [Level 181 floor collection](../../../../Evidence/MatchVillains237/Derived/Campaign101_200/Level181JesterCompletionAndCannon.json)

Unity 2022.3.62f3 captured the four selected frames from the live 720 × 1600 GameplayScreen with Direct3D 11. The receipt includes the native PNG, stored WebP, definition, and capture log hashes. [Evidence receipt](Evidence.json)
