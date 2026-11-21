# Review 259 — original covered-floor obstacle art

9 November 2026. The next new reference-observed obstacle is the spreading floor introduced in the isolated Level 4 candidate. Its model, save state, renderer, HUD binding and tutorial are in the project; this review replaces the temporary magenta floor square with original artwork. The active Level 4 remains the existing moss level.

## Asset and integration

- Source: `ArtSource/GameBoard/CoveredFloor_RainSeal_R1_Source.png`. Runtime sprite: `Unity/Assets/HeartOfTheRain/Gameplay/Art/RevisionR2/Resources/HOTR_GameplayR2/Obstacles/Obstacle_CoveredFloor_RainSeal_R1.png` with a new GUID. The 64×64 RGBA import has 64 pixels per unit, no mipmaps, and no texture compression. Approved existing sprite GUIDs were not changed.
- `CoveredFloorVisual255` loads that sprite for covered cells and the objective icon. It validates the imported size and world scale before constructing any board surfaces, so a missing or incorrectly imported asset fails explicitly. The optional floor is still drawn only on active cells beneath gems; it cannot overhang a cell.
- The art uses a dark rain-water center, a violet-blue wet rim and restrained gold corner glints. The edge remains visible around a gem at phone-sized board cells. It is an original design; the reference game's sprite was not copied.

Image generation used the built-in imagegen tool. Final prompt: “Create one original square top-down match-3 covered-floor sprite for Heart of the Rain: dark twilight-blue enchanted rain-water center, readable violet-blue wet rim, subtle raindrop motif, restrained lantern-gold inner-corner glints, crisp at 64 pixels, artwork inside the cell, transparent outside the tile, no text, grid, mockup or character; do not reproduce Match Villains.” The selected output was copied into the workspace and mechanically resized to the runtime sprite.

## Verification

- [Native Unity GPU geometry](../../Verification/Evidence/Review259/FloorVisual_Checks.json): 77 masked active cells, four transparent excluded corners, floor sprite within a 64-pixel cell, captures at [360×640](../../Verification/Evidence/Review259/FloorPreview_360x640.png) and [390×844](../../Verification/Evidence/Review259/FloorPreview_390x844.png).
- [Native Unity Play Mode](../../Verification/Evidence/Review259/FloorGameplay_Checks.json): actual `GameplayScreen` shows one covered cell at 30/76, then four at 29/73 after the guided swap; HUD objective binds the new floor sprite; returning to the live moss level clears the optional renderers. [Settled board](../../Verification/Evidence/Review259/FloorGameplay_AfterGuidedTurn_390x844.png).
- [Native Editor baseline](../../Verification/Evidence/Review259/Native_Checks.json): 535 passed, zero failed. No C# warning or error appeared in the three Unity runs.

## Activation gate

This is project-integrated candidate artwork, not an Android or production obstacle. Reviews 256–258 still identify a Level 4 refill/power topology gap and exceptionally fast objective-seeking paths. Before the candidate replaces live Level 4, finish gameplay tuning, visual approval on Android, save/restart and history-gate checks. Design later newly observed obstacle types as separate original components only after their behavior and cell role are recorded; avoid inferring mechanics from screenshots alone.

The retained reference inventory next introduces Violets (Level 7), Emeralds (Level 11), Ghosts (Level 16), Colored Bulbs (Level 23) and Soil (Level 32). None has a matching live HOTR goal family or asset yet. Each needs a behavior trace, original board/HUD art, authored level data, save/replay coverage and native gameplay verification before activation.
