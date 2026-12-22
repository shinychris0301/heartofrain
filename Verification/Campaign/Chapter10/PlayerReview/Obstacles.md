# Obstacles and goal counters · Levels 451–500

16 December 2026 · Golden Heart

[Unity and reference openings](../Gallery.html) · [Hen and coin animations](../Motion/Gallery.html) · [Petal sequence](Petals454.html) · [Per-level difficulty](Difficulty.md)

## Two visible errors and the swap path

### The order on 453

The [reference opening](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_7fba4c39-7dde-40bb-94e0-3b0dcea97685/Screens/20261209T223658_126708000_Continuous_L453_Play_after.png) shows 33 Crates, 30 Golden Eggs and 16 Bulbs from left to right. Our [earlier Unity screenshot](Before453.png) showed 16 Rainlights, 33 Crates and 30 Golden Eggs. The level already stored the right goals. A cabinet-specific sorting rule moved its objective to the front when the game drew the counter. The [updated opening](../Openings/Level453.png) keeps the authored order, including the existing Rainlight artwork for the reference Bulbs.

### Petals on 454

The [recorded board](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Layouts/Level454.json) starts its Confetti counter at zero. A [later reference frame](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225313_209762100_Continuous_L454_A3_G0_11_after_4.png) shows 32 and both Egg goals complete. Golden Heart represents the collectible layer with Petals. The number can go up when a Blossom Reel opens, then down as the player collects the Petals.

When several powers fired together, a later power could collect a Petal before its bed appeared. The counter briefly fell as low as −16 on retry seed 454173. The corrected animation lets the bed appear over 0.16 seconds, then clears the square and launches the collectible. Unrelated power effects continue on their original clocks. The same change applies when a Turtle triggers the chain.

[Watch the Unity recording](Petals454.mp4) · [Read the live HUD](Petals454-HUD.csv) · [Frame and move receipts](Petals454.json)

The example follows the rightmost column, fourth row from the bottom. Times are seconds into move 10's power chain on seed 454173. The first column was measured from the old presentation code. The second was verified on the live Unity GameplayScreen.

| Event | Before | After |
|---|---:|---:|
| Bed appears | 2.845 | 2.845 |
| Square clears | 1.710 | 3.005 |
| Flight starts | 1.710 | 3.085 |
| Petal reaches the counter | 1.710 | 3.565 |

The [chain](Petals454-Chain.png), [bed reveal](Petals454-Reveal.png), [flights](Petals454-Flight.png) and [collection](Petals454-Arrival.png) are individual 720 × 1600 frames. The live counter stayed between 4 and 33 across all 67 captured frames. The timing follows Golden Heart's existing bed reveal and flight durations. The recordings establish the behavior of the counter, without prescribing this exact timing.

### Playback after a swap

The first live capture exposed a second path. The game copies board data twice when it prepares swap animations on a worker thread. These copies had lost the Chapter 10 marker, so the live swap bypassed the timing correction even though the full-level playback check passed. The worker now receives the marker, the covered cells of each Blueprint and the Turtle count including the two in the vault on 480. On [495](../Gallery.html#level495), only cells under the irregular sheets wait for the reveal. The uncovered gap remains outside the sheet. No level masks, move limits or model rewards changed.

## The large Blueprint on 455

[Compare the Rocket tests](Level455/Gallery.html) and [read the detailed analysis](Level455/README.md). Two horizontal Rockets running along row 5 remove two pins in row 9 here. Both stay attached in the recording. A Golden Seeker and vertical Rocket remove only two of ten pins in the attack here, while the reference opens the entire sheet. The original winning routes cannot test this by themselves because the moves and refills differ.

The [Unity timing fix](Level455/Gallery.html#fix) holds sleeve damage until the paper clears during overlapping attacks. All 183 release tests agree with the background worker. This correction was made after the QA APK used for the Android run. The game still uses sheet-wide pin selection. [A separate model experiment](Level455/Experiment/README.md) fixes both outcomes on reconstructed positions and changes all 18 saved solutions for the six affected stages. The experiment is excluded from the Android build and from the counts below.

## What was checked

| Check | Result |
|---|---|
| [Before](BeforePlayback.json) and [after](ObstaclePlayback.json) playback | 150 archived clears, 2,165 inputs and 225,141 counter samples at 24 Hz per pass. The original pass found 39 negative counts on 454. It also found 65 early removals and nine zero-length flights among 78 Petals painted and collected in a single chain. The new pass found none. The affected timing checks span 454, 465, 475, 481, 485 and 491. |
| [Swap and full-board comparison](DetachedGeometry.json) | 2,023 swaps qualified for the background job. Compiling all 2,165 inputs both ways gave matching phase durations, 187,461 motions and 11,159 collection flights. All 11 Blueprint shapes preserved 248 covered positions and excluded eight cells inside their bounding rectangles. The three seeds covered 33 reveals and 50 Turtle roll tracks on 480. |
| [Nesting boxes](../Layouts.md#when-hens-move) | The supplied frames and intervening video frame support 326 changes of nest on 13 levels. Watch the asymmetric groups on 469, the four corners on 472 and the empty alternate group on 484. The Unity [bridge removal](../Motion/Gallery.html#bridge) shows both occupied and empty boxes breaking together. |
| [Snow, Rain Keys and covers](../Checks/ObstacleContacts.csv) | The separate [board probes](../Checks/ObstacleChecks.json) cover Snow removal, delayed key release, sheet protection during starting grants and shuffles, and the five lower refill lanes on 498. Tool use leaves the move count unchanged. |
| [Level 500](../Reward/README.md) | The first recorded Bomb tap yielded 20 coins in both games. Later refills diverge. The campaign service credits the balance on the first clear and preserves it when reopened. |

The counter and geometry sweeps run the Unity-compiled assembly under .NET. The frame sequence is a separate Unity Editor capture. The [survey notes](../Layouts.md) identify hidden layers reconstructed from later reveals. Exact placement behind every opaque cover and random refill parity cannot be confirmed from the available material.

## Repeat the checks

After a Unity compile, run these commands from the repository root on E. Close the Editor before the capture step. The scripts use the existing Chapter 10 route archive.

```powershell
$review = 'Verification/Campaign/Chapter10/PlayerReview'
foreach ($script in 'run_playback','run_geometry','capture_petals') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/$script.ps1"
    if ($LASTEXITCODE) { throw "Chapter 10 check failed in $script" }
}
./.venv/Scripts/python -B "$review/package_petals.py"
```

[HUD logic](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [Power chain](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs) · [Turtle timeline](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) · [Swap preparation](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs) · [Native capture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenPetalReview.cs)

