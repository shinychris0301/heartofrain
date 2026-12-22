# Level 455 · The pinned blueprint

[Turn 5 reveal](Move5.mp4) · [Turn 4](Move4.mp4) · [Start of turn 3](Move3.mp4) · [Reconstructed move 10](Move10.mp4) · [Reconstructed move 7](Move7.mp4)

The game hides the five right columns behind one sheet with twelve pins. Both versions use two groups of six at the left edge. The [reference opening](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225539_790096900_Continuous_L455_A1_G0_1_before_0.png) has a nearly vertical line of heads. [Golden Heart](AllPins.png) staggers each pair by 0.37 tile horizontally. Both cover 50 cells. The game rejects those cells as swap endpoints or direct power activations while the sheet is attached.

## Ordinary campaign route

[Android input records](Device.json) give the event counts. I replayed those inputs in the [Unity GameplayScreen](../../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenSheet455Review.cs) and checked every ending fingerprint against [Level455.json](../../../WinningReplays.zip). The videos show that Editor replay at 720 × 1600. The timestamps use the [Unity playback clock](Frames.csv) relative to input, with [events](Events.csv) inside each step. The first frame precedes the gesture. The clock can hold still during setup. These times describe gameplay presentation, with no measurement of phone latency.

| Turn | Attached pins | Contacts on the playback clock |
| --- | --- | --- |
| 1–2 | 12 → 12 | No sheet contacts |
| 3 | 12 → 8 | Rocket at 0.454 s, two pins at 0.858 s, one at 2.580 s. The clip covers the first 1.6 s. |
| 4 | 8 → 4 | A match removes one at 0.170 s. Three leave together at 1.251 s. |
| 5 | 4 → 0 | Three leave at 0.640 s. The bottom pin leaves at 1.145 s. |

Turn 5 starts with [four pins](FourPins.png). At [1.000 s](OnePin.png), three displaced heads are still flying and one is attached near the lower edge. The last pin releases 80 ms before the paper starts closing at 1.225 s. The [edges meet](Release.png) over 190 ms, about five frame intervals at 24 fps. The [rollers lift, tilt and fall](Rollers.png) after the paper has gone. A new refill starts at 1.625 s. A separate match at 1.675 s cracks [one sleeve on the second row](After.png) from 2 to 1. The ten tracks retain 3, 3, 4, 4, 3, 3, 4, 4, 3, 3 HP from top to bottom, and the Emerald goal stays at ten. Camera binding begins at 2.475 s. The settled step begins at 3.055 s.

The [rules](../../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineObstacleRules.cs) choose the nearest remaining fastener for a qualifying contact. A hit can remove a faraway pin when nearby ones have gone. The model protects the entire sheet until the wave ends. The [pin effect](../../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineImpactEffects.cs) projects an intact rotating head for up to 770 ms, with a shadow, a brief flash and fragments. The [surface](../../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNinePresentation.cs) clips the paper from both horizontal edges while the roller effects continue over the revealed pieces.

## Reconstructed inputs

The next two controls reproduce the visible left chamber. The hidden source random state is unknown. Golden Heart generates its own targets and refills. Coordinates start from zero at the bottom left.

**Attempt 2, move 10** uses the [ten-pin board](Move10-Before.png) and a Golden Seeker swapped with a vertical Rocket from (1,6) to (1,5). The [two deliveries](Move10-Wave.png) target (4,9) and (8,0) at 2.475 and 2.675 s. Each takes one pin, leaving eight. Later matches take one pin at 3.175 s and two at 3.645 s. The [settled board](Move10-After.png) has five still attached. See the [isolated first-wave test](../Payload/Payload.cs) for the separate targeting experiment. No target override was used in either video.

**Attempt 1, move 7** starts from the [17-move chamber](Move7-Before.png) in the [source sequence](../../../../../Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/Level455_BlueprintAndJars.json). The horizontal Rocket + Bomb swap from (3,5) to (3,4) removes the last pin at 1.456 s. The sheet begins closing at 1.536 s. [Rocket trails cross the exposed tracks](Move7-Wave.png) while the rollers meet. [All ten sleeves remain sealed](Move7-After.png) when the move finishes. The source at 16 moves shows six fully green shafts, one cracked and three closed. The ending screenshots alone cannot distinguish the source’s direct hits from cascade damage.

**Attempt 1, move 5** is a [separate two-Rocket control](../Row/Row5.mp4) using a [matching refill](../Row/Row455.cs). The left 40 cells match the recorded board both before and after the tap at (1,5). Golden Heart ejects the two pins in row 9 at 0.501 and 0.781 s, followed by [release](../Row/Row5-Release.png) at 0.861 s. This local random stream was selected specifically for that comparison.

The [managed probe](SheetProbe.json) runs the ordinary first five turns, 18 opening-based controls, and six additional A1 controls. In the opening-based controls with twelve pins, a horizontal Rocket strips one in its first wave, Rocket + Bomb strips four, and Bomb strips ten, then two more by cascade. Hammer, Ram and Axe each strip one. With three left, a Rocket takes one and the combo takes three. With one left, either takes one. For the transcribed A1 chamber, tapping only the Rocket also releases the sheet. A later match cracks the first sleeve. Each control logs direct hits separately from subsequent matches.

## Reproduction

Run in Windows PowerShell from the project root on E with Unity Editor closed. The captures use one Editor at a time. The managed probe reads the compiled game assembly. The ordinary route packager also checks the cached Android L455 receipt.

```powershell
$review = 'Verification/Campaign/Chapter10/PlayerReview/Level455/Sheet'
& "$review/capture_sheet.ps1"
& "$review/run_probe.ps1"
& ./.venv/Scripts/python -B "$review/package_sheet.py"
& "$review/capture_contrast.ps1"
& ./.venv/Scripts/python -B "$review/package_contrast.py"
```

[Ordinary capture manifest](Capture.json) · [Reconstruction manifest](Transcribed.json) · [Reconstruction events](TranscribedEvents.csv) · [Reconstruction frames](TranscribedFrames.csv)
