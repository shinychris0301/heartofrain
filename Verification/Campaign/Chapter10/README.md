# Chapter 10 · The Well of Our Promise

15 December 2026 · Golden Heart · Levels 451–500 · Unity 2022.3.62f3

[Android player review](PlayerReview/Gallery.html) · [Difficulty by stage](PlayerReview/Difficulty.md) · [Level 455 Blueprint](PlayerReview/Level455/Gallery.html)

[Compare all 50 openings](Gallery.html) · [Watch the eight clips](Motion/Gallery.html) · [Read the level 451 tutorial](Tutorial451.png) · [Review the artwork](Artwork.md)

## Hens and Golden Eggs

On [451](Gallery.html#level451), match beside a hen or hit her with a power to collect a Golden Egg. An empty nesting box blocks its square and gives no egg. A Hammer can collect from a hen. Tapping an empty box with it leaves the inventory unchanged. A single activation counts each hen once. Later hits during a cascade can produce more eggs from the same hen.

Hens stay in place until the move settles. They change nests even on a move that collects no eggs. Tools use no move and leave that cycle alone. Look for the lone hen alternating with thirteen on [469](Gallery.html#level469), the clockwise circuit of the four corners on [472](Gallery.html#level472) and the turn with no visible hens on [484](Gallery.html#level484). The patterned Eggs on 454, 466 and 472 have separate counters. The [cycle review](Layouts.md#when-hens-move) compares 326 observed changes on 13 levels, including the intervening frame at 462. The Unity checks counted 692 eggs and 185 visible changes of nest across the 24 winning routes. Of those changes, 77 followed turns with no eggs.

The [contact animation](Motion/Gallery.html#egg) lifts the hen, sends out feathers and straw and arcs an egg into the goal. The [last collection on 452](Motion/Gallery.html#bridge) frees both bridges. Roofs fly up, posts spin outwards and the lower rails drop while the board refills. The model removes all boxes together, including empty ones. Reduced motion shortens the flight paths and keeps the count and release timing. See the [impact frame](Motion/Bridge.png) and [frame receipts](Motion/Capture.json).

[Rules](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTenObstacleRules.cs) · [Presentation](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTenPresentation.cs) · [Focused tests](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenMechanicsReview.cs)

## Layout and behavior decisions

The [survey](Layouts.md) links the original frames, including reveals after covers open. It compares all 4,080 playable positions, 247 grouped counts, move limits and goal order. The [opening audit](OpeningAudit.json) expands the authored obstacles to their occupied squares and checks the corresponding Unity snapshots. The 369 nesting boxes across 24 boards include six initially inside the vault on 460. The 23 exposed openings have 177 visible hens. The chapter also has 412 Snow cells and 217 snowmen. Eleven Blueprint sheets cover six levels, with 74 pins. Each sheet protects its own cells until all its pins come out.

* **465** uses the three paired Guardian Seals seen when the sheet lifts. The supplied ledger calls these SpikeTraps.
* **490** has 95 playable positions. [Four recordings](Layouts.md#two-cutouts-at-490) show two permanent cutouts in the fourth column where the original survey counted tiles. The original source files are preserved.
* **498** needs five [refilling lanes under the sculptures](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_bff736eb-8133-48cb-9c59-c04a7eaebcb4/Screens/20261210T150329_700528200_Continuous_L498_A1_G1_1_after_1.png). Without those entries 26 of 27 comparison trials ran out of legal moves. With the temporary entries all 27 used the full 17 moves and ended at the move limit. Breaking a sculpture restores normal gravity in that column. The three winning routes are separate tests.
* **500** is an [18-move reward round](Reward/README.md). Eight paired seals, nine coins, 24 Rockets and ten Bombs fill 59 cells. Each coin collected adds one to the running total. The first clear saves that amount plus the ordinary 50 coins. Retrying settlement or replaying the completed board cannot award the same balance again.

Some layers hidden by solid covers, the phase behind the closed vault on 460 and the initial red count on 480 are inferred. Regular colors use Leaf, Heart, Sun and Water Drop. Temporary bonuses are excluded from the fixed layouts. Refill randomness can change later cascades. On 500 the reference Bomb tap produced 20 coins in both runs. The following Rocket pair reached 53 in the authored run and 51 in the recording.

## Verification

| Evidence | Coverage |
|---|---|
| [GameplayScreen openings](CaptureManifest.json) and [model snapshots](NativeOpeningSnapshots.zip) | 50 real 720 × 1600 Unity Editor screenshots paired with the supplied frames. The [earlier level hashes](EarlierLevels.sha256) cover 450 definitions and their metadata. |
| [Results per level](RouteResults.csv) and [Unity receipts](PlayVerification.json) | All 50 accelerated screen playbacks cleared in 724 moves with 175 power pairs. The model cleared all 150 primary and retry openings, with checkpoint restores after all 2,165 inputs. Final screen results use the reruns of 455, 490, 495 and 498. The regression check reuses three archived routes per level from 301 through 450. |
| [Replay inputs](WinningReplays.zip) | The same seeds and moves can be replayed. A solved route establishes reachability. It does not measure typical player difficulty. |
| [Managed board probes](Checks/ObstacleChecks.json) and [per-level contacts](Checks/ObstacleContacts.csv) | 1,350 attempts included 31,006 inputs, 1,917 power combinations and 6,320 mid-run restores. Separate checks covered 5,105 opening tool requests and 108 scenarios with pieces under pinned sheets. They also checked Snow removal, Rain Key release and Golden Egg contacts. The managed tests execute the Unity-compiled game assembly under .NET without rendering. |
| [Progression checks](Frontier/ChapterTenFrontier.json) and [reward receipt](Reward/UnityReward.json) | A profile through 450 opens 451. A profile through 500 sees the 501 frontier. Both chapter chests settle once. The reward test reopens a local file-backed profile. |

The initial checks cover the Unity Editor and the managed game model. A [separate Android player review](PlayerReview/README.md) on 16 December 2026 cleared all 50 stages and tested chapter settlement. See the [level 455 analysis](PlayerReview/Level455/README.md) for the remaining Blueprint differences. The later sleeve timing fix was verified in the Unity Editor. Physical-device performance and store submission are outside this review.

## Repeat from the project root on E

Close Unity before the batch runs. The scripts use one Editor at a time and put temporary output under `.verification-cache/Chapter10`. The stage named `Wide` replays the four selected boards at the same resolution.

```powershell
$review = 'Verification/Campaign/Chapter10'
foreach ($script in 'author_levels','Reward/author_reward','level_reports','bind_catalog') {
    ./.venv/Scripts/python -B "$review/$script.py" --check
    if ($LASTEXITCODE) { throw "Comparison failed in $script" }
}
./.venv/Scripts/python -B "$review/review_hens.py"
if ($LASTEXITCODE) { throw "Hen cycle comparison failed" }
foreach ($stage in 'Verify','Routes','Mechanics','Openings','Cards','Frontier','Motion','Replay','Wide','Regression') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run_review.ps1" -Stage $stage -RetrySeeds
    if ($LASTEXITCODE) { throw "Editor failed in $stage" }
}
foreach ($probe in 'Checks/run_obstacles','Reward/run_probe') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/$probe.ps1"
    if ($LASTEXITCODE) { throw "Probe failed in $probe" }
}
foreach ($script in 'opening_gallery','package_motion','publish_review','audit_openings','Reward/publish_reward') {
    ./.venv/Scripts/python -B "$review/$script.py"
    if ($LASTEXITCODE) { throw "Review failed in $script" }
}
```
