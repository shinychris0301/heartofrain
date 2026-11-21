# Review 252 — Level 3 cascade variation and Level 4 scope

9 November 2026. This review uses the project's two independent Match Villains Level 3 recordings and a native Unity model sweep. It changes verification code and documentation only. No gameplay rule, level data, APK, backend catalog, or production service was changed.

## Level 3 first turn

Both recorded sessions start Level 3 with the same 9×9 opening, 30 moves and 40 crates, and both swap the center blue and green gems in top-down rows 3–4, column 5. The Windows recording settles at **29 moves / 28 crates** with two TNT bodies and a flyer-like body. The independent BlueStacks recording settles at **29 / 35** with two TNT bodies and one striped power. Their results differ despite the same visible opening and input. [Equal-frame comparison](../../Verification/Evidence/Review252/Comparison.html).

Frames in `Verification/Evidence/MatchVillains237/Windows/20261108T160054_578893100.mkv` show the Windows first turn reducing the goal in successive stages: **40 → 36 → 31 → 30 → 29 → 28**, all while the move counter remains 29. This is a continuing refill/cascade, rather than twelve crates removed by the initial match alone. The reference recordings do not expose the refill seed or complete internal match ordering.

`ReferenceCascade252Verification` ran the same first swipe on the active HOTR Level 3 model for 512 deterministic seeds (1000–1511). Native Unity 2022.3.62f3 passed. Settled crate totals ranged **28–36**. Six seeds ended at 28, and 99 ended at 35; four of the 28-crate samples and five of the 35-crate samples left at least two Bombs. One 28-crate sample left two Bombs and a Rocket. The fixed authored seed ends at 33; the earlier LDPlayer run ended at 36. See [full histogram, phase trace and power coordinates](../../Verification/Evidence/Review252/CascadeNativeLocations.json).

The model can therefore produce both observed **crate totals** without a rule change. This does **not** establish identical power positions, refill order, animation timing or hidden Match Villains mechanics. Selecting a seed merely to reproduce one recorded result would narrow natural variation without evidence that this improves play. No seed was forced and no matcher rule was changed.

## Next gameplay implementation: Level 4

Level 4 is a new mechanic, not another crate layout. The reference opening has **77 playable cells** in a 9×9 outline with the four corners absent, 30 moves, one initially covered center cell, and a goal of covering the other **76** cells. Its tutorial says to make matches on the covered cell to spread the floor effect. The guided first move reduces the remaining count from 76 to 73; the recorded Windows attempt wins after eight accepted moves with 22 remaining. The BlueStacks Level 4 pilot independently records the guided first move and a win. Evidence: `ObservedLevels.json` Level 4, `Windows/Screens/20261108T162342_492789100_L004_SyrupTutorialDismiss_after.png`, and `ADBBlueStacks/NativeCampaign/Levels/L004.json`.

HOTR Level 4 currently has **73 active cells and 14 moss obstacles to clear**. Replacing only its JSON or HUD number would leave the opposite win condition and create invalid model state. Its current mechanics and saved attempts remain intact until the spread feature is implemented as a versioned level:

1. Add a separate covered-cell set and remaining-cell goal to `BoardModel`, snapshots and durable checkpoints; keep old attempt hashes bound to their original definitions.
2. Define spread from matches touching covered cells and from power effects launched on covered cells. Test the observed guided first move and later rocket/combination samples. Do not infer a universal rule from one montage frame.
3. Render the floor state beneath gems with Heart of the Rain's own art treatment, and update the goal icon, tutorial and accessibility text. Keep existing tile and booster art.
4. Test all 77 active cells, propagation, replay/restart, win settlement, and independent seeds in Unity and Android. Prepare a backend catalog draft, then use the Review247 hosted-history gate before any public rollout.

No Level 4 art or mechanic was substituted in this review; its existing moss level remains playable. The specific spread rule outside the sampled matches and powers still requires validation against the retained reference recordings.
