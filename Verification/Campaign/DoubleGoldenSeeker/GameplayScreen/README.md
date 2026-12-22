# Golden Seeker pair on the game board

Unity 2022.3.62f3 rendered a Level 18 checkpoint at 720 × 1600 using the live GameplayScreen. The fixture placed two Golden Seekers on adjacent cells and restored the checkpoint before each run. A drag from (3, 1) to (4, 1) consumed both powers and reduced the move counter from 30 to 29. The screen displayed the merge, five Golden Seekers in flight and impacts on all five assigned cells. The portrait captures use the existing Golden Seeker sprite sheets. [Six-frame sequence](Storyboard.jpg) · [Full portrait during flight](FiveInFlight.png)

With Reduced Motion off and on, the screen accepted one action, settled once and produced the same final board fingerprint, `25e093cdfd523223`. The two records list each sampled stage and the number of distinct impact cells. [Standard motion](Standard.json) · [Reduced Motion](Reduced.json) · [Native Editor log excerpt](Unity.log)

Run `HeartOfTheRain.Verification.ChapterTwoDraftVerification.CheckDoubleGoldenGameplay` in a graphical Unity batch Editor. The `HOTR_CHAPTER_TWO_CAPTURE_OUTPUT` environment variable selects the output directory on E. [Capture fixture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/GoldenSeekerPairGraphics.cs)
