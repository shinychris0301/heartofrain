# Review 253 — Level 4 covered-floor state foundation

9 November 2026. The next reference-backed feature is Level 4's 77-cell floor coverage objective. This change adds a **model and save-state foundation** for it. The active Level 4 still uses the existing 73-cell moss configuration, so players do not yet see the new mechanic. No APK, hosted catalog, VPS service, or production release was changed.

## What the code now supports

- An optional `coveredFloorCells` list on a level definition seeds permanent floor coverage. A `floor` goal is the number of active cells not covered. The model rejects a missing or inconsistent floor goal, coverage outside the board, and duplicate seed cells.
- Board snapshots retain a detached, ordered copy of covered cells. A floor level uses checkpoint version 2; existing levels keep version 1. Loading a floor checkpoint checks its version, seed persistence, cell coordinates, duplicates, and goal count. Old moss checkpoints remain valid under the unchanged Level 4 definition.
- Campaign replay fingerprints include covered-cell positions for floor levels. The string used to hash levels without covered floor remains unchanged.

The model does **not yet spread** coverage on matches or powers. There is no floor rendering, HUD icon, tutorial, or playable Level 4 switch in this change. The observed first tutorial action (76 to 73 remaining) guides the next mechanic implementation, but the recordings do not determine every propagation case. Review 252 records those evidence limits.

## Verification

Native Unity 2022.3.62f3 [floor-state report](../../Verification/Evidence/Review253/FloorNativeR3.json): a 9×9 board with four corners absent has 77 active cells, one covered center cell and 76 remaining. Version 2 save/restore retains a later two-cell covered state; six forged states are rejected. A legacy Level 4 checkpoint stays at version 1 and retains its replay fingerprint.

The broader [native baseline report](../../Verification/Evidence/Review253/Native_Checks.json) passed **535 checks, zero failures**, including all 50 current campaign openings and five recorded winning replays. These are Editor/model checks. Android rendering and gameplay of the new floor mechanic remain untested because it is not active.

## Next implementation gate

Derive a propagation rule from the retained Level 4 action sequence, implement it in the model, and test the guided 76→73 first action plus rocket interactions. Then add a distinct floor visual beneath gems, HUD/tutorial bindings, a versioned Level 4 definition, and Android evidence. The Review 247 hosted-history gate applies before changing the server catalog or releasing it.
