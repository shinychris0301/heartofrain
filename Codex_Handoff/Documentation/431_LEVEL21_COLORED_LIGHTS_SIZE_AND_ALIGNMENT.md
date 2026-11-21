# Level 21: colored lights, four-cell alignment and readable cabinet contents

Owner subsequently approved Level21 and requested Level22. The verified replacement is documented in Review432; the approved Level21 test package was removed after its manual report was archived. Original qualification details below are retained.

17 November 2026. Owner approved Level 20, requested the separate Level 21 phone preview, then reported small interior lights and an upward-shifted four-cell cabinet. This review addresses those issues only. Level 22 has not started. The current preview is separate from the installed main game and its profile.

## Four-cell alignment and light size

The approved cabinet textures have unequal transparent margins. Centering the whole PNG placed the visible cabinet too high. New sprite aliases use measured opaque-art pivots: closed `(0.5032,0.5654)` and open `(0.5004,0.5275)`. Uniform canvas sizes of 2.20888 and 2.26499 cells respectively produce a centered silhouette inside the 2x2 footprint; its visible height is approximately 1.92 cells. Original artwork, texture GUIDs and board coordinates are preserved; neither geometry nor aspect ratio changes.

The small lights previously came from baked stage artwork. The new presentation uses the approved empty frame plus four individual approved rainlight sprites. Each visible light is approximately 0.527 cells high / 0.344 cells wide, fits its shelf compartment and retains gold caps and white highlights. Slots are upper-left Leaf/green, upper-right Drop/blue, lower-left Heart/red and lower-right Sun/yellow. A scoped glass shader recolors the glass only. Closed/open crossfade, independent disappearance, colored collection flight and final frame fade use the actual contact timeline. Old baked tiny-light stages are excluded from this revised presentation.

## Reference review and behavior

Provenance: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L021.json`; curated original bytes and hashes in `Verification/Evidence/GoldenHeart/Review431/Reference/Receipt.json`.

- First contact opens a cabinet without collecting a light.
- Reference move 3 removes yellow and red from the upper-right cabinet while green and blue stay in their original slots. The previous fixed removal order did not implement this.
- Reference move 6 leaves10 lights and move 7 leaves7. The old global two-cabinet-contact ceiling was incorrect for this revision.
- Adjacent matches now collect their corresponding remaining light. Matching a color already absent from that cabinet does nothing. Direct powers release one existing light per activation; same-activation deduplication remains. Exact unspecified-power color priority is not isolated by the footage; selecting the first remaining slot is an explicit local rule.
- A cabinet persists until its last light is collected, then all four footprint cells refill. Empty shelf positions inside a partly filled cabinet are not permanently empty board cells.

`cabinetColorVersion=1` and `cabinetHitLimitPerTurn=0` are scoped to this Level 21 revision. `Piece.color` stores its four-bit light mask; it is not a new ordinary tile ID. Durable checkpoints use version8. Damage retains before/after masks and goal collections retain the actual color. Exact previous Level 21 JSON and fixed-order/two-hit rules remain available through `HOTR_LegacyLevels431`; older pre-integration definitions also remain resolvable.

## Preserved adaptation and known limits

The reference has9 columns and8 rows. This app retains its previously approved9x9 /81cell adaptation,27 moves, four cabinets,16 lights and all 65 authored ordinary opening colors. The extra free row is local y3. All56 visible reference ordinary colors are represented in their adapted positions.

The reference's first middle swipe is rejected by this adaptation; the extra row prevents its vertical match. The local bottom swipe `(4,0)->(4,1)` opens both lower cabinets and produces26 moves /16 lights with two open and two closed cabinets. It is a matching stage/counter checkpoint, not the same gesture. Local seed58221 is unchanged. Main Home attempts can use attempt-specific seeds.

The reference winning route uses13 moves and retains14. The local checked-handler route uses6 and retains21. This is not a human difficulty benchmark or proof of exact refill/cascade/RNG equivalence. Exact later reference effects, power priority and human balance remain open. The seven-second localized cabinet role introduction is verified; it is not a new guided swipe tutorial. Earlier Review426 guided-tutorial gaps remain open.

## Qualification and artifacts

Native Unity2022.3.62f3: **957 checks /9 GPU samples**, zero engine errors. Opaque cabinet outlines remain inside their four-cell bounds and their bounding-box centers stay within3 pixels on a640 pixel /2.5 cell readback, for closed/open/partly emptied states. GPU tests verify larger light dimensions and all four glass colors. Model tests cover independent colors, absent-color contacts, three cabinets responding in one turn, exact checkpoint recovery, rejected malformed masks, full ordinary clear, normal four-color refills and retained predecessor behavior.

Regressions: previous cabinet21 **53**, Level 20 **7,163**, Level19 **4,275**, localized introduction **755**, saved definitions **768**. The saved-definition fixture was updated to expect the explicitly revised active Level 21 and additionally verify the retained prior JSON/checkpoint. The old cabinet fixture's stale assumption that later Level36 had no pacing limit was narrowed to its actual fixed-order-version invariant. Initial failed fixture/cleanup checks are archived under `Diagnostics`; final reports pass.

Android uses the existing qualified Unity6000.3.27f1 clone. Final B builds with zero Unity errors or warnings. The initial A build had eight remote Android SDK package-manifest warnings; it also exposed a test-controller mistake that failed to resume gameplay after the introduction. The controller callback was corrected and recompiled, without changing cabinet runtime code, before Final B. Failed reports remain under `Diagnostics`. No engine/SDK upgrade was made. Clone settings and production guards are restored by hash. All generated workspaces, caches, logs and APKs are on E:.

Physical-device run, final manual installation and source/clone hashes are recorded in `Verification/Evidence/GoldenHeart/Review431/Findings.json`, `Phone/DeviceChecks.json` and `Phone/InstalledReceipt.json`. The automatic audit uses a fresh Android OS opening gesture, then a fresh ordinary route through checked GameplayScreen input handlers at normal playback speed, and retry. It must not be described as a wholly manual touch playthrough. Native tests flag in-board lamp masking, but do not separately certify SpriteMask clipping with a dedicated mask GPU fixture. Inspect the installed-screen evidence for the actual appearance.

Final B on realme RMX3938 passes **2,270 sampled frames**, all six ordinary route actions and retry. Four cabinet openings, sixteen light collections and four retirements occur once; up to seven contacts are observed in one turn. All per-action move/goal/mask/HP states match native. Closed/open-four/partial/flight/retirement phases are observed. Runtime errors, exceptions, retired-tile draws, old cabinet-stage draws, cabinet-bound violations, lamp-material mismatches and HUD-counter mismatches are zero. Tool stock is unchanged. Closed/open and partly emptied phone images were visually inspected for four-cell centering and shelf fit.

One simultaneous screenshot request did not produce `PartialLights.png`; the original device report and explicit omission remain in `Phone/ScreenshotTransfers.json`. The independently captured settled `AfterAction2.png` shows the same partial-light state and is used in the comparison. All other requested images were retrieved. This capture omission is not hidden or represented as a missing gameplay phase.

Final APK hash matches the installed package. Fresh manual Level21 has 27 moves, sixteen lights, four closed cabinets and zero accepted actions, with no automatic input or timeout. The prior approved Level20 QA report was archived and `com.heartoftherain.review430` removed after replacement verification. Current QA431 and the main game remain installed. Main app data is untouched. Cleanup receipt: `Phone/CleanupReceipt.json`.

- APK: `E:\HOTR_BuildTemp\Review431\GoldenHeart_GameplayReview431B.apk`.
- Package: `com.heartoftherain.review431`; label `Golden Heart - Level 21 Test`.
- SHA-256: `64d56fc09dbea89e461bcc9b7adc2e39cf2bc099a0f50126a381ece9beb7597d`.
- Comparison: `Verification/Evidence/GoldenHeart/Review431/Comparison.html`.

## Changed files

Runtime paths below are relative to `Unity/Assets/HeartOfTheRain`:

- `M46/Runtime/M46AtlasBank.cs`: visible-art pivots, uniform sprite sizing, prewarming and edit-mode-safe sprite cleanup.
- `M46/Runtime/ColoredCabinetPresentation431.cs`, `M48/Runtime/AdvancedObstaclePresentationPure.cs`: independent large lights, frame and collection presentation.
- `Gameplay/Art/Review431/Resources/HOTR_Cabinet431/Light.shader`: preserve gold/highlights while coloring the glass.
- `M47/Runtime/GameplayScreen.cs`, `GameplayHUD.cs`: scoped material binding and reset for pooled goal images.
- `M46/Runtime/ColoredCabinet431.cs`, `BoardModel.cs`, `BoardContinuation.cs`, `BoardPlayback.cs`, `BoardPresentation.cs`, `M48/Runtime/AdvancedObstacleRulesPure.cs`: versioned mask-based state, contacts and playback data.
- `M47/Data/Levels/C01_L021.json`, `Resources/HOTR_LegacyLevels431`, `App/Profile/Runtime/VersionedLevel117.cs`: opt-in and retained exact definition.
- `App/PreLevel/Runtime/ObstacleIntroductionRules.cs`: localized seven-second explanation and correct cabinet artwork.
- Native/device fixtures and `Verification/Tools/Review431`: normal-speed physical qualification, installed-artifact hashing and review report generation.

The main installed game/profile, backend catalog and RuStore release are unchanged. Stop at Level 21 for owner review.
