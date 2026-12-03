# Turtle power-up timing

## Sustained Rocket crawl on build 399

The Level 138 follow-up measured Rocket heads at about 2% of their authored speed while a lane waited for a falling tile. The updated presentation uses full-speed passes with a short fade at each clearance gap. [Cause and flight-speed verification](RocketFlightPacing/README.md)

## Multiple Rockets during a Turtle roll

The Level 138 investigation reproduced stationary Rocket heads on the realme and reproduced a slow or stalled playback clock in Unity. Rockets now have independent travel timing, the fall guard only intervenes if a whole fall would be skipped, and the screen clock advances through sub-tick pose windows. [Cause, simulation and phone recording](RollingRocketFreeze/README.md)

## Successive Rockets on Level 138

The follow-up reproduced a separate whole-animation hold in consecutive Rocket chains. The new fix keeps each direction moving on its own clock and preserves the falling-tile hit order. [Successive Rocket investigation](SuccessiveRockets138/README.md)

## Level 138 on the realme Note 60x

The Level 138 report reproduced on a realme Note 60x (RMX3938, Android 16). The isolated Android test app replayed the same ordinary swap on a copied board from the reported run. One mode used the geometry capture shipped in build 397. The other used the corrected capture. Both used the same saved board, gameplay scene, assets and renderer. [Side-by-side handset recording](PhysicalLevel138/Level138-Phone-Comparison.mp4) · [Test receipt](PhysicalLevel138/Results.json)

The background worker copied the level geometry twice. Build 397 dropped the Chapter 3 version and authored Turtle entries on the first copy. The second copy could no longer recognize a Turtle level, so it put the roll and the power-ups in separate playback phases. The worker now retains the fields needed to identify the Turtle rules and copies the entries into its own geometry. [Worker implementation](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs)

| Phone replay | Build 397 timing | Fixed timing |
|---|---:|---:|
| Turtle contact to Golden Seeker lift | 1.20 s | 33 ms |
| Accepted swap to follow-on Bomb flash | 7.72 s | 1.17 s |
| Accepted swap to settled board | 11.34 s | 4.73 s |

The first two rows use the playback clocks captured on the handset. In the fixed recording the Seeker lifts while the Turtle is still rolling. The Bomb flashes in the same playback phase, and the two Seekers it strikes lift together. Both modes finish with the same board fingerprint. The owner’s active attempt was closed with permission before testing. The temporary test app was removed and the phone returned to the installed build 397 with 137 clears and Level 138 available. Both saved profiles were byte-identical across the isolated test. [Build 397 trace](PhysicalLevel138/397-Playback.json) · [Fixed trace](PhysicalLevel138/fixed-Playback.json)

Unity 2022.3.62f3 verified repeated geometry capture on all six Chapter 3 Turtle levels (108, 114, 126, 133, 138 and 146). A separate Level 138 fixture verified background-worker and foreground timing parity and drew the struck Bomb and rolling Turtle together. [Unity regression](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterThreeTurtleWorkerVerification.cs)

Signed build 398 (0.9.209) includes this fix. The realme upgraded in place with both save files intact and opened Home with Level 138 ready. [Installed build and handset verification](../Release398/README.md)

## 2 December 2026 follow-up

In build 396, crossing an already-queued Orb, Rain Seeker or Golden Seeker could retire its idle sprite before the first authored activation sprite. The current handoff starts from a visible charge, using the earlier eligible contact if the Turtle reaches an already-queued item before the parent effect appears. The original model activation still runs once.

A wait for a falling tile or a different Turtle could also pause every downstream contact. The two directions of a Rocket now follow separate clocks. Bomb, Orb and Seeker impacts wait for the cells they actually affect, and follow-on powers begin from their own parent contact with one frame of anticipation. This is presentation timing. The resolver still owns target choice, refills, obstacle damage and goal progress. [Turtle timeline](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) · [Animation](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs)

In the retained Level 76 run, the curled Turtle closes on the TNT at 6.072 s. The TNT flashes by 6.121 s and the Turtle continues rolling through the explosion. Gems begin to fall while the roll is still visible. The Level 78 run shows two winged follow-on powers lifting by 4.358 s while the parent burst is still visible, with rolling and refill later overlapping their flight. The separate Level 51 recording shows a later Rocket hitting a tile after it falls into the lane. [Level 76 footage](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_04319157-439a-413e-9bc5-ed5eb2789050/Video/MV237_20261119T041837_982801800_0001.mp4) · [Level 78 footage](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_17b9c09f-0dfc-4544-99d4-a6b096644af4/Video/MV237_20261119T051231_779152200_0001.mp4) · [Level 51 Rocket refill](../Chapter2Reference/Level51Review/ReferencePowerTiming51/TwoHorizontalRockets/DoubleRocketFallingRehit.md)

Unity reproduced six blank handoffs on the previous playback and passed all 80 handoffs with the fix. GameplayScreen captures showed an already-queued Orb visible before, during and after its activation handoff. A separate Level 51 component placed a Bomb in the clear half of a Turtle-struck Rocket's path. The Rocket reached it at 0.7890 s and the Bomb flashed at 0.8224 s while three targets in the other half still waited over 300 ms for clearance. [Queued Orb handoff](QueuedOrbHandoff.webp) · [Follow-on Bomb](FollowOnBombFlash.webp) · [Native checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoTurtleStrikeTiming.cs)

The campaign audit exercised 2,270 scenarios across 150 levels. It found zero cross-power damage-order violations, premature obstacle removals or model-step mutations. Unity also verified worker and resource parity for delayed impacts, simultaneous triggers, a physical crossing that comes first and the delayed Launcher Pod path used on Level 138. The older screenshot suites in the reference archive preserve earlier windup and whole-track hold timings. [Clock integration](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/TurtlePowerItemClockIntegration51Verification.cs) · [Campaign audit](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChainSimultaneityAudit.cs)

## Build 395 fix for signed build 394 (0.9.205)

In the leftward mixed-item replay, a Turtle crossed a vertical Rocket whose payload needed clearance. The playback hold started just before Ignition and delayed the entire visible activation by 1.068 seconds.

A newly struck power now plays its source animation at the crossing. Rockets ignite and both projectiles move within the source cell while the sweep waits for clearance. Bombs play their source burst on the same clock as their sound and haptic feedback. Target hits, obstacle damage and refill keep their causal timing. Items already activated by another effect retain their existing activation.

The Unity timing suite replayed 72 cases with 68 fresh strikes and 12 already queued sources. It covered 11 holds that previously delayed launch. The 36 mid-roll controls launched within 33.3 ms. Six prior-fall inputs were rebuilt in memory using the current refill rule while the historical fixtures were retained.

The held-clock integration suite passed. In the native Unity GameplayScreen component capture, both vertical Rocket heads are visible 46 ms after the strike, while the Turtle is still rolling and the payload clock is held. [Gameplay capture](HeldVerticalRocket.webp)

## Earlier timing review

Unity 2022.3.62f3 replays reproduce the delay on the previous code. A rolling Turtle struck a horizontal Rocket 470 ms into the phase, and the Rocket ignited a full second after the strike.

The Turtle strike now starts the power-up at the crossed cell and skips the normal windup. When a later impact depends on a tile arriving or on another hit, that impact waits at its own point in the animation. Power-ups already activated by another effect keep that activation.

- The timing regression replayed 72 Level 51 fixtures covering 80 contacts, including 12 already queued activations and four cases with multiple struck items. All 36 mid-roll controls launched in 33.3 ms across horizontal Rockets, vertical Rockets, Bombs, Rainbow Orbs, Rain Seekers and Golden Seekers.
- The native contact-window suite covered 11 contacts, including repeated 400 ms frame stalls. The clock-integration suite confirmed that delayed hits, goal flights and feedback agree with the background playback worker.
- Three authored Level 51 routes cleared in the Unity GameplayScreen. The captured frame shows the Golden Seeker lifting from its struck cell as the Turtle rolls past. [Gameplay capture](GoldenSeeker.jpg)
- The older Level 52–55 GPU suites reported failures on both the previous and current code. Levels 52 and 53 omit combo windup in their contact probe. Levels 54 and 55 report mismatches against archived schedules.
