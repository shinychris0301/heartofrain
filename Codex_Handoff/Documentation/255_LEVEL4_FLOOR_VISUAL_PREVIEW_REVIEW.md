# Review 255 — isolated Level 4 covered-floor preview

9 November 2026. This review adds the rendering path for the optional covered-floor model from Reviews 253–254. The **active Level 4 remains the existing moss level**. No Android APK, hosted catalog, or production build was changed.

## What changed

- `CoveredFloorVisual255` creates a 64-pixel-pitch, RainSlate-colored board surface and mask from a floor level's active cells. Its bright magenta covered-cell sprite sits beneath gems and stays within one cell. It creates no new external art or GUID replacements.
- `GameplayScreen` uses that board, mask and per-cell covered layer only when a level has the `floor` goal. It updates the visible cells from the current playback snapshot, and disposes those assets on reload/destruction. Reloading the live moss Level 4 clears the floor renderers and objective icon.
- `GameplayHUD` uses the floor tile as the objective icon in its header and intro. The objective counter continues to come from the model.

## Verification

- [Unity native baseline](../../Verification/Evidence/Review255/Native_Checks.json): **535 passed, zero failed** after the renderer was added.
- [Unity GPU geometry check](../../Verification/Evidence/Review255/FloorVisual_Checks.json): 77 masked cell centers, four transparent corners, tile alpha contained in one cell, plus [360×640](../../Verification/Evidence/Review255/FloorPreview_360x640.png) and [390×844](../../Verification/Evidence/Review255/FloorPreview_390x844.png) isolated surface captures.
- [Unity Editor Play Mode](../../Verification/Evidence/Review255/FloorGameplay_Checks.json): the actual `GameplayScreen` starts with one covered cell and 76 remaining, then displays four covered cells, 73 remaining and 29 moves after the guided swap. Its floor objective image and visible `73` counter are checked. A reload of the active moss level confirms no floor sprite or icon leaks into it. [Opening](../../Verification/Evidence/Review255/FloorGameplay_Opening_390x844.png) and [settled board](../../Verification/Evidence/Review255/FloorGameplay_AfterGuidedTurn_390x844.png) are camera-only captures; the HUD is asserted in code and is not in those images.

The fixture refills from nine top spawn points so its board remains full. Most opening gem colors are synthetic; reproducing the first guided total does not establish the rest of the reference sequence.

## Remaining before activation

Author a versioned Level 4 definition from the complete recorded opening, add localized floor tutorial wording, and compare the full action sequence and completion behavior. Check Android at both portrait sizes, save/restart, power combinations and goal animation. Preserve prior Level 4 art and hashes for unfinished attempts, then run the Review 247 history gate before changing a hosted catalog. The current preview is **not** an Android or production-parity claim.
