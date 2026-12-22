# Level 455 · The horizontal Rockets on move five

The [before frame](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225600_304134200_Continuous_L455_A1_G0_4_after_2.png) shows 19 moves left and two pins still attached to the lower left edge of the Blueprint. The two pins flying above the board are already detached. Tapping the horizontal Rocket in the second column triggers another one beside it. In the [next frame](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225603_436763300_Continuous_L455_A1_G0_5_after_0.png) 18 moves remain and both attached pins are still there. All ten Emeralds and three Cameras remain hidden.

Counting from the top, both Rockets travel along **row 5**. The stacked pins sit on **row 9**. In Unity's lower-left coordinates the tap is `(1,5)`, the second Rocket is at `(2,5)` and the pins share `(4,1)`. The source tap at pixel `(170,797)` corresponds to zero-based row 4, column 1 of the reference grid. Pin indices 4 and 10 identify the two local attachments.

## Reconstruction

The [managed probe](Row455.cs) replays the first four local moves to obtain a valid checkpoint with the Golden Egg goal complete. It then replaces the four visible columns and two attachments with the observed opening for move five. From top to bottom the 40 visible pieces are `YYBY / YBGB / GBGQ / GYBG / RHHB / YGRG / BYBB / BYRY / YRYR / BBYY`. H marks horizontal Rockets and Q marks the Bomb.

The [before report](BeforeRow455.json) reproduces the defect in the Unity-compiled game assembly beginning `5db8f200`. The two row 5 Rockets removed pins 4 and 10 in sequence before any refill. The game revealed the right side four rows away from the contact.

The local checkpoint produces a new top row of `RGGG`, causing a later match. To isolate the two shots, a second run sets the local refill state to 233. That yields the observed `BBGY` top row, an exact match for all 40 visible pieces after gravity and no extra match. The two pins still disappeared in this controlled replay. The chosen value reproduces the four visible tiles. The original game's internal random state is unknown.

| Control with the same refill | Pins removed by Rockets before the fix | Expected after correction |
|---|---:|---:|
| Row 5, one Rocket | 1 | 0 |
| Row 5, observed two Rockets | 2 | 0 |
| Row 9, one Rocket | 1 | 1 |
| Row 9, two Rockets | 2 | 2 |
| Row 9, one Rocket and one remaining pin | 1 | 1 |

Only the two-Rocket row 5 case is a recorded input. The others are local controls. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./run.ps1 -CheckMatch` from this folder to test a proposed gameplay correction. The current gameplay rule still fails that optional assertion. Run without the switch to record the behavior as it is. Use `-Baseline` without `-CheckMatch` to recreate the before report from the frozen baseline. The optional `-Assembly` parameter selects a compiled game DLL. This check renders no frames.
