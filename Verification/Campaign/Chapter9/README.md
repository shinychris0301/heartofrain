# Chapter 9 · Songs in the Orchard

[Player review on Android](PlayerReview/README.md) · [Browse all 50 stages](PlayerReview/Gallery.html) · [Difficulty and play notes](PlayerReview/Difficulty.md)

[Compare the 50 openings](Gallery.html) · [Watch ten effects in both motion settings](Motion/Gallery.html) · [Compare five moves before and after](Motion/Gallery.html#comparisons) · [Review the clears](RouteResults.csv)

The campaign spans levels 401–450. The [board comparison](BoardGeometry.csv) covers 4,315 playable cells across 44 boards measuring 9 × 11, four measuring 9 × 10 and two measuring 8 × 11. The [obstacle report](ObstacleCounts.csv) compares 241 counts, including grouped obstacles, layers and items inside other objects. Each level keeps the move limit and goal values in its recorded layout.

The gallery places a production Unity GameplayScreen screenshot beside its supplied recording. Clear **Align boards** to see the full screens. Select any image to open its original file. The [capture manifest](CaptureManifest.json) identifies the opening seed, definition, source layout and both images by SHA-256.

## What changed

* The [motion review](ObstacleStudy.md#recording-notes) links each effect to the supplied footage. Snowmen shed recognizable clothing and ice. Blueprint pins tumble independently, and both ends of a sheet roll toward the middle. Rain Coils, Spring Reservoirs, Fish Capsules, Blossom Reels and Snap Blooms now show where their pieces originate and land.
* [Snow and Blueprints](ObstacleStudy.md) introduce multi-layer targets, regrowth, pins and independent sheet reveals. The [mechanics notes](Mechanics.md) identify the rules inferred from the recordings. [Original sprites](Artwork.md) and their animation pieces live in the Unity project.
* The placed objects cover 2,620 cells from 1,812 anchors. The [snapshot audit](OpeningAudit.json) expands the footprints and checks each owner, anchor, layer, key head and pin against the authored board. Some cells have more than one layer. The 1,004 snow cells, 438 snowmen and 151 pins are recorded separately.
* Covered Lasers and Cameras stay inactive. A Turtle strike removes the exposed snow layer or raised snowman at its point of impact. On level 440 the two temporary refill points below the Lockers stop dividing the board after their shared quota is met. Watch Lanterns can then fall through the cleared spaces.
* A [file-backed profile test](Frontier/ChapterNineFrontier.json) opens level 401 from a previous level 400 save. A first clear of 450 opens the existing Chapter 10 story illustration and grants the Chapter 9 chest once. The next displayed level, 451, opens the campaign boundary notice.

## Interpreting the results

| Unity 2022.3.62f3 check | Result |
|---|---|
| Standard openings through the live GameplayScreen | 50 wins in 663 moves, using 169 power-up pairs |
| Standard and retry routes through the board model | 150 wins in 2,011 moves, using 491 power-up pairs |
| Saved state restored after each model action | 2,011 identical checkpoint round trips |
| Generator animation checks in standard and reduced motion | 2,470 sampled frames covering 226 emissions and 372 petal placements |
| Previous chapter regression | All 300 archived routes for levels 301–400 passed |

Level 431 used all 22 moves on the standard route and 21 moves on both retries. Level 450 used its last move on the standard route. Every standard route used at least one pair of power-ups. The standard routes are included in both totals.

[PlayVerification.json](PlayVerification.json) records the route, move and checkpoint totals. A power-up pair counts one swap of two powers. The screen run uses the production GameplayScreen in Unity Play Mode with accelerated playback. Its input sequences contain ordinary taps and swaps. The effect clips use a separate normal-speed capture at 24 frames per second with both motion settings. The two retry openings per board run in the Unity board model.

The effects revision repeated the model, mechanics and regression checks. It recorded 25 new GameplayScreen clips for [ten pairs and five matched comparisons](Motion/Gallery.html). The following player review corrected the [Rain Key reveal](PlayerReview/Obstacles.md) and [level 405 tutorial](PlayerReview/Tutorials.md), recaptured the openings and checked all 50 primary clears on Android. The board definitions and move sequences are unchanged.

The routes demonstrate that every goal can be met within the supplied move limit. They use automated search and do not estimate a human win rate. The table covers Unity Editor runs. The [separate Android results](PlayerReview/AndroidResults.json) cover gameplay on a single LDPlayer guest. Neither measures device frame rates or server behavior.

## Reproduce the checks

Run the following from the project root on E: with the project closed in Unity. The review script launches Unity 2022.3.62f3 once per stage. It records output in `.verification-cache/Chapter9` and uses the archived inputs when starting with an empty cache.

```powershell
$review = 'Verification/Campaign/Chapter9'
./.venv/Scripts/python -B "$review/author_levels.py" --check
./.venv/Scripts/python -B "$review/bind_catalog.py" --check
./.venv/Scripts/python -B "$review/level_reports.py" --check
foreach ($stage in 'Verify','Mechanics','Openings','Cards','Frontier','Routes','Regression','Replay','Motion','Wide') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run_review.ps1" -Stage $stage -RetrySeeds
    if ($LASTEXITCODE) { throw "Chapter 9 failed at $stage" }
}
foreach ($script in 'opening_gallery','publish_review','audit_openings','package_motion') {
    ./.venv/Scripts/python -B "$review/$script.py"
    if ($LASTEXITCODE) { throw "Chapter 9 failed at $script" }
}
```

The [earlier-level hashes](EarlierLevels.sha256) cover the 400 JSON definitions and their 400 Unity metadata files at the start of this work. The regression stage separately replays the 300 archived opening and retry routes from levels 301–400. The comparison scripts only read the Match Villains evidence.
