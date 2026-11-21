# Review 334 — Level 24 local gameplay

## Result

Level 24 is integrated into the local Unity campaign as a reference-informed 9-column, 10-row board with 82 active cells, 32 moves, 16 Spirit Boxes, eight 2×2 rainlight cabinets, and goals of 40 spirits and 32 bulbs. Two cutouts and lower refill points preserve the stepped obstacle layout. The retained Match Villains opening has eight columns and 72 active slots; HOTR adds one playable column to meet its approved nine-column rule. See the [opening and gameplay comparison](../../Verification/Evidence/Review334/Comparison.html).

The former Level 24 definition (`4ea1ecd2dc26a870b2b8445e6a62a3ec03c8e776effce582d195ec10c4f3768d`) and its exact board graphics are retained in `Resources/HOTR_LegacyLevels334`. `VersionedLevel117` selects them by saved-attempt configuration hash. The active definition is `7c9211dde56a7b9da7be68421776577a9b536703d205ec2858eaed7051760617`. Case and crystal introductions move to their next actual appearances, Levels 25 and 30.

## Verification

- Unity 2022 candidate model: `PASS_LEVEL24_CANDIDATE`, 72 checks. The checked path wins in 22 actions with 10 moves left, restores every settled checkpoint and leaves no empty cells.
- Isolated Unity 6 Android preview on realme RMX3938: `PASS_LEVEL24_ANDROID`, 22 accepted actions, both goals zero, 10 moves remaining, zero vacant cells, zero managed errors or exceptions. Native opening, cabinet-open, Spirit Box release and terminal captures are in `Verification/Evidence/Review334/Realme`. The dynamic active-cell board surface and mask show all ten rows and both cutouts without clipping. The preview uses `com.heartoftherain.integration334` and does not modify the production app.
- The Android-tested JSON and final active JSON differ only in descriptive `targetTypeCount`, `metrics`, and `integrationNotes`; all gameplay fields were compared before integration. The final JSON passed the Unity candidate test again.
- After local integration, Unity 2022 campaign, versioned saved-attempt, graphics guard and obstacle-introduction checks passed. Reports are in `Verification/Evidence/Review334/Integrated`.

## Limits and next work

The reference evidence includes one AI-assisted completion, not a human difficulty study. HOTR retains its own cabinet and Spirit Box mechanics; exact Match Villains mechanics are not established from the opening image. LDPlayer rejected this APK with `INSTALL_FAILED_MEDIA_UNAVAILABLE`; the realme device run passed. No hosted level catalog or signed RuStore release changed. Level 25 is next for reference review.
