# Local Home results on levels 269 and 282

Unity 2022.3.62f3 played two previously recorded visible-board attempts through the Home level button, pre-level Play button and the running GameplayScreen. Every tap or swipe reached the same board fingerprint as the recorded action. The 49 inputs each spent one move and produced one settlement event.

| Level | Visible result | Profile reopened from disk |
| --- | --- | --- |
| 269 | The last of 25 moves cleared the level. Home showed the victory animation and returned to the next level. [Victory capture](Home269Celebration.webp) | Progress advanced from 268 to 269. The first-clear receipt recorded 50 coins and one star. Lives stayed at five. [Win receipt](Home269.json) |
| 282 | After 24 moves the game offered five more for 900 coins. The profile still had all five lives while the offer was open. A confirmed decline opened the retry preview. [Continue capture](Home282Continue.webp) | Lives dropped from five to four. Coins stayed at 6,250 and completed levels stayed at 281. [Loss receipt](Home282.json) |

Each run used a separate disposable file profile with the appropriate chapter history. The fixture supplied the recorded attempt ID immediately after pressing Play. Home used its normal seed derivation, reservation and transaction code. Board animations used accelerated playback. The victory and Continue captures came from the native Editor at 720 × 1600. [Fixture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerPassHomeFlow.cs) · [Capture and log hashes](Evidence.json)

The level 269 inputs are in `Replays/Level269.json` inside the player receipts archive. The level 282 input record covers the Turtle beside a firing Orb on turn 13. [Level 269 source inputs](../Checks/PlayerReceipts.zip) · [Level 282 source inputs](../Obstacles261/Level282.json)
