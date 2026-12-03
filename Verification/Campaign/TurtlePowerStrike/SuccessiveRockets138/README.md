# Successive Rockets on Level 138

The copied board came from the affected realme. A copied Continue resumed the board with five moves. Swiping from `(5,5)` to `(6,5)` made a vertical Rocket. From that board, tapping `(4,3)` started three successive Rockets. Tapping `(3,5)` instead started a Rocket that hit a Bomb, which triggered two more Rockets together. Coordinates use zero-based columns and bottom-up rows. [Board fixture](Level138-BoardBeforeRocketBirth.json)

In build 398, waiting for a falling tile could hold a whole Rocket animation. The direct chain delayed the starts of the second and third Rockets by 364 ms and 293 ms after their incoming hits. In the Bomb branch, both Rocket tracks held for 1.734 s after launch. These replays eventually settled.

The same input now starts each chained Rocket at its incoming contact once the source is in place. Each direction has its own travel clock. A head keeps moving as it approaches a cell that needs time to refill. The impact still lands when the cell is ready, and simultaneous Rockets retain their shared ignition. The fix changes playback timing and preserves the model's target selection, refill order and board result. [Runtime change](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs)

Unity 2022.3.62f3 checked 152 Level 138 branches and captured 21 multi-Rocket cases. All 21 reached the same settled board on both versions. The fixed renderer showed no stationary on-board Rocket head over the 60 ms observation threshold. The regression also verified a mixed-axis refill, the two newly made Rocket branches and return to playable idle. The wider audit covered 2,270 scenarios across all 150 levels with zero cross-power hit-order violations, premature obstacle removals or model-step mutations. [Native results](NativeResults.json) · [Regression code](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/SuccessiveRocketPlaybackVerification.cs)

## Physical-device comparison

On the realme Note 60x with Android 16, an isolated ARM64 test app used the exact build 398 compiler and the corrected compiler in separate runs. Each run used the same copied board, renderer and player gestures. The setup swap created the same Rocket in all four runs. [Handset results](PhoneResults.json)

- The Bomb triggered both Rockets in the same frame. With build 398 timing, both held visible Rocket heads in place for 1.7 seconds. With the fix, the heads moved throughout the sampled flight and the two Rockets still launched together. [Bomb-triggered Rockets](Level138-Phone-27.mp4)
- In the three-Rocket sequence, the newly made Rocket ignited about 0.37 seconds earlier and the third ignited about 0.66 seconds earlier. The two versions reached the same playable board for each branch. [Three successive Rockets](Level138-Phone-26.mp4)

The test app was removed after the recordings. The phone returned to the installed signed build 398, and both production save files matched their hashes from before the test.
