# Level 19: restore the approved purple emerald casing

Owner approved Level19 on17 November and requested Level20. The approved old phone QA429 was removed only after the final Level20 replacement was qualified; its manual report is archived in Review429/Phone/OwnerApproved20261117.json. See Review430 for the current installed preview.

17 November 2026. The owner clarified that the existing Level 19 pillars should use the same purple cover as Level 13. Level 18 has leaf beds and Spirit Boxes, with no emerald pillars; its layout remains unchanged. Level 19 is IN_REVIEW and Level 20 has not started.

## Implementation

The sole production runtime change is in `Unity/Assets/HeartOfTheRain/M47/Runtime/EmeraldColumnVisual417.cs`: the Level 19 casing material no longer applies the gray/slate conversion (`_SlateAmount` is zero), and its fragment material inherits the same purple palette. The existing Level 13 painted texture, shader, native crop and texel density are reused. Level 19 retains its shorter seven-section geometry and fixed grinder.

No new artwork is introduced. Level 13, 18 and 19 definitions, BoardModel, obstacle rules, covered-column presentation, saved-definition resolver and casing shader are hash-identical to Review428. Obstacle color ID 6 remains unchanged; the requested visual palette does not rewrite saved actor identities or regular tile colors.

The existing behavior remains: the first independent hit cracks only its target casing, the second exposes the full green core, and later core hits shorten the rod. Purple casing fragments and green core/grinder fragments retain separate textures/materials. Neighboring casings remain intact until contacted.

## Verification

Native Unity 2022.3.62f3 passes **4,275 checks / 38 GPU samples**, with zero engine errors. Tests compare the actual Level 13 and Level 19 material resources and settings, sample purple casing pixels, render sealed/cracked/exposed/retracted phases and exercise actual SpriteMask clipping. The exact route and all per-action move/objective counters match the preceding qualified build.

The final A Android build has zero Unity errors and warnings. The physical realme RMX3938 passes a fresh Android OS opening swipe, a separate fourteen-action checked-handler clear at normal playback speed, and retry. This is not a wholly manual touch playthrough. Across **5,226 sampled frames**, there are zero audited runtime errors, exceptions, retired/legacy draws, body-bound violations, mesh mismatches or HUD mismatches. Body and fragment materials both pass the purple-material check. The route retains fifteen moves and accounts for exactly ten cover losses, thirty-five core sections, five pillars, thirty spirits and thirty-three emitter retirements.

Five opaque casing-center pixels from the installed manual screen are approximately RGB 125–126 / 106–107 / 144–145, compared with the earlier gray 152 / 154 / 168. Native and physical images confirm the purple covers and isolated green crack.

The final installed APK hash is verified. `Golden Heart - Level 19 Test` is left at a fresh manual opening with 29 moves, zero accepted actions, no automatic input and no timeout. As previously requested, superseded phone previews `com.heartoftherain.review427` and `com.heartoftherain.review428` were removed only after the replacement was qualified; their manual reports were archived. The main game/profile remains untouched.

- APK: `E:\HOTR_BuildTemp\Review429\GoldenHeart_GameplayReview429A.apk`.
- Package: `com.heartoftherain.review429`.
- SHA-256: `e8e5c5f84f2c5bdbf6acc8d44c641ed5608be806cad553408c41f82bec371d82`.
- Evidence: `Verification/Evidence/GoldenHeart/Review429/Comparison.html`, `Findings.json`, `BeforeSource.json`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json`.
- New qualification fixtures: `Verification/Editor/LevelNineteenPurple429Verification.cs` and `Level19Device429CompileCheck.cs` under `Unity/Assets/HeartOfTheRain`, plus `Verification/Tools/Review429`.

Review428's gray GPU captures document the superseded variant; Review429 provides the current purple qualification. Later reference contact/refill/difficulty parity and Review426 tutorial gaps remain open. No main-app release, backend catalog switch or RuStore upload is performed. Source remains Unity 2022.3.62f3; Android uses the existing qualified Unity 6 clone. All generated project/build/cache/log/APK paths remain on E:.
