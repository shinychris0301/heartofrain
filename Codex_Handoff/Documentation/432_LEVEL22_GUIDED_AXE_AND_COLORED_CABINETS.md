# Level 22: guided free Axe, crates and colored cabinets

Owner subsequently approved Level22. Review433 provides the next separate Level23 preview. The approved Level22 QA package was removed after the replacement passed physical checks and its manual report was archived. Original qualification details below are retained.

17 November 2026. Owner approved Level21 and requested the next separate phone test. This review covers Level22 only. Level23 has not started. Main installed game/profile, backend catalog and RuStore release remain unchanged.

## Preserved reference opening

Level22 retains nine columns, eleven rows,89 active cells,27 moves,53 one-hit crates, four2x2 cabinets,16 lights and all20 authored ordinary opening colors. All20 visible ordinary reference colors already match the current board. The ten actual outside cells remain excluded; cabinet wells remain physical board cells. The existing606x734 dynamic surface and mask cover all eleven rows. Approved crate artwork and its moving destruction debris are retained.

Reference provenance: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L022.json`; hash-verified opening, tutorial, free action, ordinary actions and terminal PNGs in `Verification/Evidence/GoldenHeart/Review432/Reference/Receipt.json`. The reference has no selected starting boosters, one mandatory free Cannon, no owned-tool use or continue, and wins in13 ordinary moves with14 remaining. This is an AI-assisted reference trace, not human balance data.

## Changes

- The approved local Axe substitution now waits for player input rather than firing from `Update`. Its role remains a column clear; the reference Cannon is not renamed to our row-clearing Ram.
- A scoped `guidedOpeningAxe` flag enables Discover, Explain and Aim. The spotlight/input shield, large approved Axe artwork, five localized languages, Free badge, hand and reduced-motion pose follow the approved Level17 tutorial style. First tool tap explains; a second tap/free-badge tap arms; only the highlighted center column accepts the grant. Wrong tools, pre-selection board taps and wrong columns cannot consume it. Settings remain accessible.
- The existing durable `openingAxeUsed` receipt owns the free transaction. No move or owned stock is spent; restart/restore cannot grant it twice. Retry deliberately creates a fresh pending tutorial.
- Cabinets reuse the approved Level21 opaque-art pivots, uniform aspect ratio, larger shelf-aligned lights, four-color glass and independent masks. Closed/open silhouettes remain within each four-cell footprint. First contact opens; adjacent matches collect their own remaining color; the final light removes the cabinet and refills its four cells.
- `cabinetColorVersion=1` replaces the old fixed-order/global-two-contact behavior only in this new Level22 revision. New checkpoints use version8. Exact previous Level22 JSON and its version5 automatic-Axe/fixed-order rules remain resolvable through `HOTR_LegacyLevels432`; older pre-integration definitions remain available too.
- The gameplay header now shows lights before crates, matching the reference. This ordering is scoped to the two-goal colored-cabinet presentation.

## Refill checkpoint and remaining differences

The old local seed58222 leaves44 crates after the free action; the reference leaves38. A bounded128-seed probe found candidates matching27 moves /38 crates /16 lights without changing any opening colors or obstacle placements. Selected local seed58259 also accepts the reference's first ordinary swipe `(4,7)->(4,6)`, but leaves32 crates versus the reference's34. This discrepancy is explicit. Matching the free-action counter does not establish the reference RNG or identical subsequent board contents. Main Home attempts may use attempt-specific seeds.

The checked local route uses9 ordinary actions after the free Axe and retains18 moves. The reference uses13 /14 left. Exact cascades/refills, direct-power light priority and human difficulty equivalence remain open. Unspecified direct powers currently release one existing light per activation using the first remaining slot; the retained footage does not isolate a universal priority. Earlier Review426 guided-tutorial gaps remain open.

## Qualification

Native Unity2022.3.62f3 passes **1,588 checks and nine GPU samples**, with zero engine errors. Tests cover the89-cell opening, all20 actual colors, full-height surface/mask,27/38/16 free-action checkpoint, rejected premature/wrong inputs, independent colored lights, exact checkpoint/receipt restoration, malformed-mask rejection, prior definition/version5 behavior, three tutorial stages, vertical target geometry, free badge/stock restoration, reduced motion, lights-first header, complete nine-action clear and normal four-color refills. GPU readbacks verify the larger light size/colors and centered closed/open/partial opaque outlines inside their four-cell bounds.

Regressions pass: legacy22 **48**, approved Level21 **957**, Level17 model **1,063**, Level17 tutorial **1,235**, introduction **755**, saved definitions **771**. The saved-definition fixture adds explicit prior-Level22 recovery and expects the scoped new guided/color flags. Initial guide-copy compile errors are retained under `Diagnostics`; final native compilation has zero errors. No unrelated gameplay rules were changed.

Android uses the existing qualified Unity6000.3.27f1 clone. Final build, physical run, installed hash and source/clone parity are recorded by `BuildB/BuildReceipt.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Findings.json`. The physical test dispatches actual Android OS tutorial inputs and the first ordinary swipe, then the remaining route through checked GameplayScreen handlers at normal playback speed, and retry. It must not be described as a wholly manual touch playthrough or human difficulty test. Screenshot requests are queued and written one per frame to avoid the simultaneous-capture omission seen in Review431.

Final B builds with **zero Unity errors or warnings**. The realme RMX3938 passes **3,585 sampled frames**, the full three-stage tutorial, blocked Discover/Explain taps, free-badge arming, wrong-column rejection, the correct free column action, the reference ordinary gesture, the remaining actions of the nine-action route and retry. All per-action moves, goals, cabinet HP and masks match native. The free action leaves27 moves /38 crates /16 lights and unchanged owned stock. Exactly53 crates, four cabinet openings, sixteen lights and four retirements complete once. All required tutorial, Axe, crate-debris, cabinet, flight and retirement phases are seen. Runtime errors/exceptions, retired-tile draws, old cabinet stages, cabinet-bound violations, lamp-material mismatches and two-goal HUD mismatches are zero. All requested screenshots were retrieved and the Explain/Aim/open-cabinet phone images were visually inspected.

Installed SHA-256: `fed40fc4ed1290cb3caefdf8d70d78651ec90ef76dc633a0b3aa2b123df5f81c`. Fresh manual mode has27 moves,53 crates,16 lights, the pending Discover stage, zero accepted moves/free actions, and no automatic input or timeout. The approved Level21 QA report was archived and `com.heartoftherain.review431` removed after replacement verification; current QA432 and the main game remain installed. Main saved data is untouched. See `Phone/CleanupReceipt.json`.

Native fixtures flag in-board sprite masking but do not independently certify SpriteMask clipping with a dedicated mask GPU fixture. The comparison uses actual installed-phone captures for the final appearance. Build settings and production guards are restored by hash. Projects, build outputs, generated caches, logs and APKs remain on E:.

## Files and review artifact

Paths below are relative to `Unity/Assets/HeartOfTheRain`:

- `M47/Runtime/OpeningAxeGuide432.cs`: localized tutorial, spotlight, input shield, free badge, vertical highlight and reduced motion.
- `M47/Runtime/GameplayScreen.cs`: guarded selection/target input, retry reset and removal of automatic action for the new guided flag. Existing non-guided definitions retain their behavior.
- `M46/Runtime/BoardModel.cs`: validated Level22 guide flag, correct-column model dispatch and scoped extension of approved colored-cabinet version1.
- `M46/Runtime/BoardPresentation.cs`: lights-first two-goal header order.
- `M47/Data/Levels/C01_L022.json`: opt-in flags and locally qualified seed; geometry/colors/goals/move budget preserved.
- `App/Profile/Runtime/VersionedLevel117.cs`, `Resources/HOTR_LegacyLevels432`: exact predecessor and geometry-safe graphics resolution.
- Native/device fixtures, saved-definition checks and `Verification/Tools/Review432`: reference bindings, bounded probe, regression/build scripts, OS input checks, capture queue, installation hashing and manual-mode restoration.

APK: `E:\HOTR_BuildTemp\Review432\GoldenHeart_GameplayReview432B.apk`; package `com.heartoftherain.review432`; label `Golden Heart - Level 22 Test`. Comparison: `Verification/Evidence/GoldenHeart/Review432/Comparison.html`. Stop at Level22 for owner review.
