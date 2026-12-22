# What changes if hits stay local?

**This is a managed experiment. The Unity project, APK, level files and saved solutions still use the original rule.** It tests a proposed explanation of the recordings. A different implementation could produce the same two outcomes.

[Comparison summary](Results.json) · [Per-move and per-attempt traces](Comparisons.zip) · [Baseline difficulty](../../Difficulty.md) · [Return to the film comparison](../Gallery.html)

## Two independent causes

1. A contact removes at most one pin at the touched coordinate for that activation. Independent children have separate activations. Contact on an empty part of the sheet does nothing. Seekers consider the occupied sites on a covered obstacle.
2. A Golden Seeker carrying a Rocket may select the same line twice when that line contains stacked pins. Both flights still require independent targets. Existing targeting otherwise stays in effect.

| Attempt 2, move 10 | Target columns | Pins left after the Rocket wave |
|---|---|---:|
| Game build | 5 and 9 | 8 |
| Game build, destinations forced to the pin column | 5 and 5 | 8 |
| Local damage and pin targets, original different-line restriction | 3 and 5 | 4 |
| Same model, forced pin column | 5 and 5 | 0 |
| Local damage, pin targets and repeated lines allowed for stacks | 5 and 5 | 0 |

In the last run, automatic targeting selected rows 10 and 1 of column 5. The source establishes the shared lane and final outcome. It does not establish a general target ranking or the exact endpoints of both flights. Six positions initially have pins, four still have a second pin. The proposed first pass removes six, and the next removes four. This is a model prediction of the split. Flame overlays in the recording obscure the precise count between passes.

The row-5 control in attempt 1 keeps both row-9 pins. The paired Rocket control on row 9 clears both, and a single Rocket down that row removes one. Both ordinary match tests from attempt 3 still pass. The two Golden Seekers still send five Seekers and leave three pins. The recording shows six airborne pieces and two pins remaining.

## Why this has a gameplay cost

[Counting contacts on unchanged snapshots](../Contacts/README.md) isolates the direct effect on pin events. The experiment below takes the additional step of playing through the changed positions. All 18 archived winning input sequences diverge and eventually request an invalid swap or tap. For seed 455037, moves 1–2 agree. Move 3 leaves ten pins instead of eight. At move 5 the cover still has eight pins. It comes off at move 7. The old move 8 makes no match. A failed recording cannot determine whether a new route exists.

The independent player then chose moves again for each resulting board. It ran the same 90 paired starting seeds on each of the six stages, with the same move budgets and policies as in the main study. There were 1,080 trials, 22,861 inputs, 3,124 power-up combinations and no detected execution faults. The comparison uses the unmodified player, whose priorities were developed on the current game. These are simulated results.

| Level | Current wins / 180 | Experiment wins / 180 | Trials ending with pins, current → experiment |
|---|---:|---:|---:|
| 455 | 43 | 13 | 0 → 3 |
| 465 | 67 | 59 | 3 → 18 |
| 470 | 0 | 0 | 20 → 120 |
| 480 | 32 | 2 | 4 → 137 |
| 490 | 6 | 0 | 24 → 125 |
| 495 | 11 | 6 | 0 → 1 |

On 455, [the replay check](Timing.cs) found that the current build lifts the sheet by move 5 in 61 of 180 trials. In the experiment just one trial did so. The median reveal moves from 6 to 12 among trials that opened the sheet. This makes the loss of time for the rest of the board measurable.

On 455, five trials won under both rules, 38 lost their wins, eight gained wins and 129 lost under both. The proposed rule changes where the board refills, how much time is left to spread Syrup and which cascades become available. On 480 and 490 the player often stops with pins attached. Any production revision needs targeted instrument checks, new solutions and another difficulty review. The evidence gives no basis for changing the move limits automatically.

## Reproduction

From the repository root with the F: workspace and Unity 2022.3.62f3 Editor response files available, use the commands below. The [compiler](compile_variant.py) copies the affected source text to a separate F: cache and redirects the compilation outputs there. The change to the row probe only removes its dependence on the original first-four-move fingerprints. The [route runner](Routes.cs) records the first difference and then keeps applying the original gestures as long as they remain legal. The [summary script](report.py) checks matching seeds, strategy, player and level hashes before publishing.

```powershell
$check = 'Verification/Campaign/Chapter10/PlayerReview/Level455/Experiment'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$check/run.ps1" -Rebuild
if ($LASTEXITCODE) { throw 'Experiment failed' }
./.venv/Scripts/python -B "$check/report.py"
```
