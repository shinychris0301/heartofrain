# Where a same-cell pin rule changes Chapter 10

Every one of the 18 [archived wins](../../../WinningReplays.zip) has at least one step where requiring contact on a live pin's cell would remove fewer pins. On turn 3 of the primary level 455 replay, a match touches `(4,5)` and `(4,6)`. The original game model removes both pins at `(4,7)`. A same-cell rule would leave both attached. Coordinates start at the lower left with zero.

| Level | First changed turn in routes 037, 109, 173 | Changed steps / steps removing pins | Same-cell removals / original removals |
| --- | --- | --- | --- |
| 455 | 3, 3, 1 | 14 / 19 | 9 / 36 |
| 465 | 7, 4, 5 | 5 / 6 | 10 / 18 |
| 470 | 1, 1, 1 | 21 / 34 | 31 / 60 |
| 480 | 1, 1, 1 | 20 / 24 | 20 / 63 |
| 490 | 4, 4, 8 | 7 / 8 | 6 / 18 |
| 495 | 1, 5, 4 | 6 / 15 | 21 / 27 |
| Total | 18 of 18 routes | 73 / 106 | 97 / 222 |

[ContactAudit.cs](ContactAudit.cs) replayed all 18 wins using the pre-review managed game assembly and checked every action's before and after fingerprints. It reconstructed adjacent match contacts and read power contacts from the recorded plans. All 222 original pin events matched by sheet, index, coordinates and time. The [receipt](ContactAudit.json) lists each step's live pins, contact cells, original removals and same-cell projection. Step numbers start at zero.

Each comparison starts with the original step's board. It filters candidates to that cell before applying the existing strike and stacking rules. Later steps still use their own original snapshots. The totals cannot predict completion, difficulty or how future boards would change.

Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./run.ps1` from this folder with .NET 10. The script uses the frozen DLL under `.verification-cache/PlayerReview451_500/Level455Tracks`. Use `-Assembly` to supply the same DLL from another location. The script checks its hash before running.
