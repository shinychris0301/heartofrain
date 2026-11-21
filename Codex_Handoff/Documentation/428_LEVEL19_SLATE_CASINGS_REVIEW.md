# Level 19: covered emeralds and Spirit Boxes

Review429 follow-up: the owner clarified that the Level19 emerald casings should reuse Level13 purple. The purple replacement passes native/physical checks and stays installed in fresh manual mode. The old QA427/428 packages were removed after archival; the main app/profile is unchanged. See 429_LEVEL19_APPROVED_PURPLE_CASINGS.md.

17 November 2026. The owner approved Level 18 and requested the next separate phone preview. Level 19 passes native and physical qualification and is IN_REVIEW. Level 20 has not started.

## Reference and preserved content

The retained `MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L019.json` manifest and hash-verified Review428 reference captures show nine columns, eleven rows, 95 active cells, four bottom odd-column voids, 29 moves, 33 persistent Spirit Box emitters, thirty spirits and five covered seven-section emerald cores. All 27 ordinary opening colors, actor positions, geometry, HP and goal totals are preserved. No new tutorial appears for these previously introduced families.

The reference shows sealed, individually cracked and exposed-core phases. These images do not independently establish every power-contact count. The implementation carries forward the owner's approved two-hit casing rule from Level 13: first hit cracks only that casing, second reveals the full green core, and subsequent bare-core hits shorten it. This evidence boundary remains explicit.

## Corrections

The previous color-6 Level 19 presentation stretched separate legacy middle/cap images and shortened the core on its first contact. The revised definition enables two durable cover layers and uses the already approved continuous rod, fixed grinder, painted casing and separate casing/core debris. A scoped slate material reproduces the reference's gray-lavender variant without recoloring the earlier purple color-3 casings. Native GPU probes verify independent phases, body boundaries, transparent margins and actual SpriteMask clipping of the slate fragments.

The reference releases eleven spirits in one turn, contradicting the old six-release ceiling. Only the revised Level 19 opts into the existing uncapped rule. One-activation deduplication remains. Its exact predecessor JSON is retained in `Resources/HOTR_LegacyLevels428/C01_L019.json`; saved attempts retain the previous seed, no-cover behavior and six-release rule.

A bounded 128-seed probe selected local seed 36020. The observed first swipe gives 28 moves / five emeralds / twenty-six spirits with all five casings intact, matching the reference checkpoint and preserving the opening colors. This does not reconstruct the reference RNG. Home attempts may use attempt-specific seeds, and later contact/refill/cascade parity and human difficulty remain unproven.

## Qualification

Native Unity 2022.3.62f3 passes **4,270 assertions and 38 GPU samples**, with zero engine errors. Tests cover isolated and deduplicated cover contacts, compiled playback state, checkpoint restoration, exact predecessor behavior, regular-color restrictions, full objective accounting, bounded meshes and HUD order. Regressions pass for Level 13 casing isolation (5,330), Level 14 (2,260), Level 18 (1,761) and saved definitions (765).

The final A Android build has zero Unity errors and warnings. The realme RMX3938 passes a fresh Android OS first swipe, followed by a fresh fourteen-action checked-handler clear at normal playback speed and retry. This is not a wholly manual touch playthrough. Across **5,279 sampled frames**, the audit observes ten cover losses, thirty-five core-section losses, five complete pillar removals, thirty spirit collections and thirty-three emitter retirements. All per-action counters match native. Intact, cracked, exposed-core, casing-debris and grinder-chip phases are observed. Runtime errors, exceptions, retired-tile draws, old pillar draws, fixed-body bounds violations, mesh mismatches and HUD mismatches are zero. Tool stock remains unchanged.

The checked route leaves fifteen moves; the retained reference leaves eighteen after eleven actions. That remaining parity gap is not closed by this test. Review426's earlier tutorial gaps also remain open.

The final APK hash matches the installed package. `Golden Heart - Level 19 Test` is left at a fresh manual opening with 29 moves and no accepted actions, automatic input or timeout. The main installed game/profile and hosted catalog are untouched.

- APK: `E:\HOTR_BuildTemp\Review428\GoldenHeart_GameplayReview428A.apk`.
- Package: `com.heartoftherain.review428`.
- SHA-256: `78e7735374bae1d21870ead42ef05b453a2158494c03646be3339e6b726a8c92`.
- Evidence: `Verification/Evidence/GoldenHeart/Review428/Comparison.html`, `Findings.json`, `NativeChecks.json`, `Phone/DeviceChecks.json` and `Phone/InstalledReceipt.json`.

## Owner's Level 18 color question

During qualification the owner asked why the purple cover changes color at Level 18. Source and retained phone/reference images confirm the cause: Review427 explicitly added Level 18 to `ConnectedGrassBed413.EnabledFor`, carrying the approved Level 7 grass-green bed, green goal icon and leaf debris into that level. The reference's leafy cover is purple. This is an explicit renderer mapping, separate from the covered emerald casing used at Levels 13/14/19. The difference has now been explained; no additional palette change is inferred from the question alone.

The previous Level 18 QA package is retained temporarily for this color comparison instead of being removed immediately. This exception and the untouched main profile are recorded in `Phone/CleanupReceipt.json`.

## Changed files and build boundary

- `M47/Data/Levels/C01_L019.json`: cover-layer and uncapped-spirit opt-ins, qualified local seed.
- `M46/Runtime/BoardModel.cs` and `M48/Runtime/AdvancedObstacleRulesPure.cs`: scoped validation and phase initialization.
- `M46/Runtime/EmeraldColumns417.cs`, `BoardPresentation.cs`, `M48/Runtime/AdvancedObstaclePresentationPure.cs`, `M47/Runtime/EmeraldColumnVisual417.cs` and `GameplayScreen.cs`: continuous covered-core rendering, separate fragment materials and emerald-first HUD binding.
- `Gameplay/Art/Review419/Resources/HOTR_Sleeve419/Casing.shader`: opt-in slate tint and sprite-UV mode; existing purple defaults remain unchanged.
- `App/Profile/Runtime/VersionedLevel117.cs` and immutable `Resources/HOTR_LegacyLevels428`: exact saved-definition resolution.
- New native/device fixtures, scripts and evidence under Review428. Existing artwork and metadata GUIDs remain intact.

Runtime paths above are relative to `Unity/Assets/HeartOfTheRain`. Source remains Unity 2022.3.62f3; Android uses the already qualified Unity 6 clone. Projects, build work, generated caches, logs and APKs use E:. No release signing, RuStore upload, live payment operation or backend deployment occurs here.
