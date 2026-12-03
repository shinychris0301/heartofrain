# Rocket playback freezes during a Turtle roll

The realme Note 60x was running signed build 398. From a copy of the latest Level 138 board, two ordinary swipes produced two Turtle rolls and four Rocket activations. Three separate Rocket tracks and four visible heads overlapped the second roll. A Rocket head stayed at the same position for 350 ms with build 398 timing. Every already-visible head moved between samples with the corrected Rocket timing. Both replays settled on the same board. [Phone recording](Level138-Rockets-During-Turtle-Roll.mp4) · [Device trace and inputs](PhysicalRollResults.json)

The investigation reproduced three ways the action could appear to freeze.

1. A waiting target could hold an entire Rocket animation, or pin an individual head at a fixed point while the Turtle kept rolling. A previous realme replay showed four heads stationary for the full 720 ms roll. Each Rocket direction now advances on its own and approaches a delayed cell continuously until it can hit. [Rocket scheduler](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) · [Earlier phone replay](../SuccessiveRockets138/README.md)
2. The fall frame guard throttled the shared clock on every frame during ongoing movement. Repaying deferred playback time could make an ordinary 100 ms frame trigger that guard again. The guard now preserves a mid-air pose only when an entire fall would be skipped. Debt repayment on a normal frame stays within the guard's threshold. [Fall frame guard](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePresentation51.cs)
3. In a simulated long-running board, a narrow animation window requested a positive time step that rounded back to the same floating-point clock value. Every later frame returned to that window. Playback now advances to the next representable sample when this happens. The simulation initializes the board clock at 43,200 seconds and injects a late frame every seventh frame. Opening a level ordinarily resets that clock. [Screen clock](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)

## Simulation results

| Level 138 replay | Before the clock fixes | With the clock fixes |
|---|---:|---:|
| Two rolls and four Rockets at 10 FPS | 12.7 s to settle | 5.9 s to settle |
| Six rolls and four Rockets at 10 FPS | Still busy at the 32.2 s cutoff | 10.5 s to settle |
| Same two-roll replay with a simulated 12-hour clock and late frames | 120 consecutive stopped frames before cutoff | 5.76 s to settle, 0 stopped frames |

Unity 2022.3.62f3 searched 1,547 possible moves from the copied board and captured 12 routes with visible Rockets during actual Turtle rolls. The native simulation drove the live `GameplayScreen` phase and clock methods with warmed assets. All 280 runs completed with one settlement callback each, including 140 runs with multiple active Rockets while a Turtle rolled. The tests covered 10, 15, 30 and 60 FPS, jitter and repeated late frames. The late-frame regression still rendered a gem in mid-fall. Across 2,270 campaign scenarios, the audit found zero cross-power hit-order violations, premature obstacle removals or model-step mutations. [Native results](NativeResults.json) · [Regression code](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/RollingRocketFreezeVerification.cs)

Signed build 399 includes the Rocket and screen clock fixes. The realme upgraded in place with both save files intact and opened Home with Level 138 ready. The clock stress metrics come from the Unity simulation. The phone recording compares the Rocket timing in the isolated QA app. [Installed build and handset verification](../../Release399/README.md)
