# Atlas shuffle clipping

The selection shade darkened the part of the Atlas animation that crossed the gaps in level 354's board. The arriving book, page swirl, glow, and sparks now draw above the shade. The shade clears as the book lifts. [Before](Level354-Before.png) · [After](Level354-After.png) · [Lift](Level354-Lift.png)

Unity 2022.3.62f3 Play Mode captured the live GameplayScreen at 720 × 1600. At 0.29 seconds, the sampled red channel over the central board gap rose from 23.9% to 99.9% of the same frame with the shade disabled. A garden sample stayed at 23.9%.

| Player action | Moves before and after | Atlas stock before and after |
| --- | --- | --- |
| Use a stocked Atlas on level 354 | 21 → 21 | 1 → 0 |
| Confirm the free tutorial shuffle on level 29 | 35 → 35 | 1 → 1 |

Both runs shuffled movable tiles, kept fixed obstacles in place, and resumed with a legal swap. [Level 29 tutorial capture](Level29-Tutorial.png)

Run `HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureAtlasShuffle` in a Unity batch editor with graphics enabled and `HOTR_CHAPTER_TWO_CAPTURE_OUTPUT` set to an E: directory. [Runtime change](../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterTimelinePure.cs) · [Play Mode check](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/AtlasShufflePlayVerification.cs)
