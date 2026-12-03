# Approved levels 51–72

All 22 live level definitions match the versions the owner approved. Nineteen have the same board shape, obstacle counts and positions, floor layout, goals and move budget as the recorded Match Villains opening. Levels 57, 71 and 72 use the owner's approved layout variations. The gallery pairs each reference with a fresh opening from the actual Unity GameplayScreen and links the approval for that level. [Compare levels 51–72](Comparison.html) · [Source comparison by level and cell](SourceAudit.json)

## Where the approved openings differ

| Level | Match Villains opening | Approved Heart of the Rain opening |
| --- | --- | --- |
| 57 | 78 playable cells, 19 moves, six cabinets, 14 Spirit Boxes and 20 eggs | 66 playable cells, 23 moves, three cabinets, eight Spirit Boxes and 16 eggs. The goals are 12 lights, 12 Spirits and 16 eggs. [Owner approval](../Level057BalancedReview/Approval/OwnerApproval.json) |
| 71 | Three upright Syrup Bottles in columns 1, 5 and 9, counting from the left | The outer bottles move in one column. The 16 reinforced crates and eight plain crates are grouped. Both openings have 90 cells and 20 moves. [Approved placement](../Level071DeviceReview/GroupedPlacementReview/README.md) |
| 72 | Two upright bottles and two crosswise bottles at the lower left, with banks of reinforced crates | The four bottles move one cell up and right, and the crate banks and ordinary tiles are rearranged. Both openings have 73 cells, 44 reinforced crates and 23 moves. [Approved placement](../Level072DeviceReview/ClusteredPlacementReview/README.md) |

Four other boards differ only in the starting colors of ordinary tiles among the opening properties checked. Frames from before the event powers landed established the colors that earlier screenshots obscured. The approved definitions are preserved for review.

| Level | Starting colors that differ | Opening features that match |
| --- | --- | --- |
| 58 | 5 of 28 | The 97-cell board, 32 crates, six emerald pillars and initial floor coverage. [Reference frame](Level58ReferenceBeforeStarters.png) · [Unity opening](Screenshots/Level58.png) |
| 61 | 22 of 27 | The central lane and its two banks of 42 two-hit Pumpkins in total. [Reference frame](Level61ReferenceBeforeStarters.png) · [Unity opening](Screenshots/Level61.png) |
| 65 | 1 of 24. A reference Heart is a Sun on the approved board. | The Pumpkin and egg placements, the two laser barriers and the floor layout. [Reference frame](Level65ReferenceBeforeStarters.png) · [Unity opening](Screenshots/Level65.png) |
| 68 | 2 of 12 | The 74-cell board and its recorded obstacle formation. [Reference frame](Level68ReferenceBeforeStarters.png) · [Unity opening](Screenshots/Level68.png) |

Across the 22 recordings, 376 of 492 exposed ordinary tiles have the same color at the same board coordinate. This count includes the three redesigned formations, where a reference gem's coordinate can contain an obstacle or lie outside the approved board. The audit records the tile or empty position for each difference. [Cell comparison](SourceAudit.json) · [Recovered video frames and times](RecoveredStarterColors.json)

## Verification

Unity 2022.3.62f3 rendered all 22 authored openings through the live GameplayScreen at 720 × 1600. Each passed the artwork check. Fifteen central board regions matched their archived Unity frames pixel for pixel. The largest average difference across the other seven was 0.179 per color channel on the 0–255 scale, on level 65's laser lines. [Capture report](CaptureReport.json) · [File and renderer hashes](CaptureManifest.json) · [Archived frame comparisons](ArchivedOpeningComparison.json)

The current gameplay model replayed the approved opening and two retries for each level. All 66 cleared every goal within budget using 573 moves in total. All 639 checkpoint restorations preserved the board and refill RNG. The 552 post-move checkpoint files or hashes retained for levels 52–72 matched. Level 51's 21 moves matched its archived move fingerprints. The 22 retained Android packages also matched the SHA-256 values in their approval records. The fresh rendering and replay runs took place in the Unity Editor. [Approved builds and replay inputs](ApprovedReplayInputs.json) · [Results by level and seed](ApprovedNativeModel.json)

The colors refer to the specific recorded openings. Refill randomness and human difficulty have separate effects on subsequent play. The owner review is currently on level 73. [Level 73 Unity opening](../Screenshots/Level73.png) · [Levels 73–100](../ReferenceReview073_100/README.md) · [Owner review status](../ReviewProgress.json)

## Reproduce the review

Run from the repository root. The capture runner requires a fresh output directory on E:.

```powershell
.\.venv\Scripts\python.exe -B Verification/Campaign/Chapter2Reference/verify_early_openings.py
& Verification/Campaign/Chapter2Draft/Review051_072/Run-Capture.ps1 -OutputDirectory E:/HOTR_BuildTemp/ApprovedOpeningRepeat
& Verification/Campaign/Chapter2Draft/Review051_072/Run-ApprovedModel.ps1 -Output E:/HOTR_BuildTemp/ApprovedRouteRepeat
python3.14.exe -B Verification/Campaign/Chapter2Reference/build_review.py --approved-review
```
