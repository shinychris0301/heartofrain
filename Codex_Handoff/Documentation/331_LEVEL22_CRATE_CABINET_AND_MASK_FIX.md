# Review 331 — Level 22 local gameplay and board mask

## Result

The local Unity campaign now uses a reference-informed Level 22: 9 columns, 11 rows, 89 active cells, 27 moves, 53 one-hit crates, four 2×2 lantern cabinets and 16 rainlights. It starts with a one-time free Axe on column 4. This is a HOTR adaptation of the reference's mandatory Cannon; it clears nine crates rather than the reference's net 15. It does not spend a move or owned Axe stock. A settled checkpoint records the action and rejects repetition after a restart.

The previous active Level 22 (`7a146715ceb3b3cd3547be127a5162d5172d0dd54999def1bad9fb22ec6e748b`) and its exact 734×734 board graphics are retained in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels331`. `VersionedLevel117` resolves that old hash for unfinished attempts. Rune stone and crystal introductions now appear at their next actual levels, 25 and 24.

## Clipping defect and correction

The first realme preview showed only nine rendered rows: Level 22 still referenced its old 606×606 surface and sprite mask even though its model had 11 rows. The mask cut off the bottom cabinets. `GameplayScreen` now selects `ActiveBoardVisual281` for this exact 9×11/89-cell board, and that renderer creates a 606×734 surface and mask from the authored cells. [Equal-size phone captures](../../Verification/Evidence/Review331/Comparison.html) show the lower cabinets in full after the change. The audit of all 50 active levels found no other surface-height mismatch under the same 64-pixel cell convention.

## Verification

- Unity 2022 candidate model: `PASS_LEVEL22_CANDIDATE`, 48 checks. Opening and all 12 accepted moves restore exactly from checkpoints, with zero vacant cells. The candidate visual test confirms a 606×734 surface and mask.
- Unity 2022 integrated checks: campaign, versioned levels, legacy graphics guard and obstacle introductions passed. These ran after the Level 22 data and saved-attempt archive were integrated; the later surface/mask fix was then checked by the focused candidate test and Android preview.
- Separate realme RMX3938 Android `GameplayScreen` preview: `PASS_LEVEL22_ANDROID`, 27 opening moves; free Axe left 27 moves and 44 crates; all four cabinets progressed; 12 accepted moves cleared both goals with 15 moves left, zero vacant cells, zero managed errors and exceptions. The corrected visual build repeated the same result. Evidence: `Verification/Evidence/Review331/RealmeVisual/Review332_DeviceChecks.json` and the opening/terminal PNGs. The test package is `com.heartoftherain.integration331`, leaving the installed production app and data intact.

## Limits and next work

The reference evidence is one AI-assisted Level 22 completion, not a human difficulty measure. Its free Cannon's exact direct footprint versus cascade cannot be isolated from the retained net goal change. The scripted HOTR clear is playability evidence, not exact reference parity. This local integration does not update the hosted level catalog or a signed RuStore build; server replay still needs the new free-Axe rule before production activation. Level 23 is the next reference-informed board to review.
