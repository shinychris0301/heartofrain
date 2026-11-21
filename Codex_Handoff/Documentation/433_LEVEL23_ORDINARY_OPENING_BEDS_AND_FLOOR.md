# Level 23: ordinary opening, joined beds, six cabinets and floor

17 November 2026. Owner approved Level22 and requested the next separate phone test. This review covers Level23 only. Level24 has not started. The main installed game/profile, backend catalog and RuStore release are unchanged.

Current state: **OWNER APPROVED on17 November2026**. Superseded on the phone by the separate Level24 Review434 after its qualification; owner-approved report archived before QA433 uninstall. Original Level23 qualification follows. Final A is installed with its SHA-256 verified. Physical optional-tool, unaided clear and retry checks pass; the app is restored to a fresh manual opening. Approved QA432 was removed after its report was archived. `Findings.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json` record the completed checks.

## Reference and opening corrections

Preserved the9x10 /82-cell mask,34 moves,40 one-hit beds, six2x2 cabinets /24 lights and74 floor targets. Eight central-right purple floor vacancies remain physical board cells. The606x670 surface and mask cover all ten rows. All ten authored ordinary colors were wrong: the reference shows Hearts and Water Drops, while the previous mapping used Leaves and Hearts. Corrected all ten actual opening colors; positions and obstacle geometry are unchanged.

Provenance: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L023.json`; original bytes and hashes are curated in `Verification/Evidence/GoldenHeart/Review433/Reference/Receipt.json`. The reference trace uses one **optional owned Cannon** and no selected starting boosters or continue. It does not show a mandatory free tool or repeated Level22 tutorial. Its16 ordinary moves leave18 moves. This AI-assisted trace is not a human balance benchmark.

The old HOTR adaptation forced an automatic free Axe before ordinary play. The new revision removes that invented requirement. Two ordinary swaps are legal at the untouched opening. Tools remain optional, with this app's approved Axe providing a column clear. A separate optional-tool case verifies exactly one stock debit and no move debit; the full-clear route then starts a fresh board and uses no tools.

## Presentation and rule bindings

- Reused the approved joined grass-green bed surface, matching goal icon and falling leaves. Adjacent beds have no transparent seams. Green blocking beds are distinct from the purple spreading floor underlay.
- Reused the approved cabinet artwork, measured opaque-art pivots, uniform sizing, larger shelf-aligned lights and four-color glass. Each of six cabinets owns an independent four-bit mask. Opening collects no light; matching adjacent colors take their own remaining slots. The last light retires the four-cell cabinet and permits refill. Same-activation deduplication remains; the disproved global two-hit cap is absent from the new revision.
- Applied the existing reviewed `floorTransportVersion=2`: floor propagates from covered contacts along outgoing paths at actual contact times. An incoming ray meeting floor only at its far end cannot paint earlier cells retroactively. A covered-source rocket carries coverage through its outgoing path.
- Header goal order matches the reference: lights, beds, floor.
- New definition uses checkpoint version8. Exact previous JSON and version5 automatic-free-Axe/fixed-order/floor-version0 rules are retained in `HOTR_LegacyLevels433`, with graphics geometry resolution. Older pre-integration definitions remain available too. No existing saved attempt is silently rewritten.

## Native qualification

Unity2022.3.62f3 passes **1,780 checks /11 GPU readbacks**, with zero engine errors. Coverage includes the corrected opening colors, two legal natural swaps, all82 active cells, eight initial floor vacancies, full-height surface/mask, optional tool accounting, mask/contact semantics, rejected malformed checkpoints, exact old/new checkpoint restoration, known-family introduction suppression and lights/beds/floor HUD order.

GPU checks verify centered closed/open/partial cabinet outlines inside their four-cell bounds, larger light sizes and actual colors. The forty-cell joined bed has160 vertices; every cell center and every internal vertical seam is opaque. One isolated hit removes exactly its own mesh cell and leaves its neighbors intact. Controlled incoming/outgoing rockets verify timed floor direction and checkpoint recovery. Native fixtures flag board masking but do not independently certify SpriteMask clipping with a dedicated mask GPU fixture.

The unchanged seed58223 clears through twelve ordinary checked actions, retaining22 moves, with all40 beds,24 lights, six cabinets and74 new floor cells accounted for. It uses no tools or free grants. Initial ordinary checkpoint:33 moves /34 beds /24 lights /74 floor. The full model/route is recorded in `NativeChecks.json` and `CheckedRoute.json`.

Regressions pass: legacy23 **65**, approved Level22 **1,588**, floor transport **2,204**, introduction **755**, saved definitions **774**. The saved-definition fixture adds explicit prior-Level23 recovery and expects the new ordinary-opening/color/floor flags. No other level's definition is changed.

## Remaining reference differences

The optional reference Cannon removes ten beds and leaves30. The local optional Axe plus its cascade removes sixteen and leaves24 at the same34-move/24-light/74-floor checkpoint. These outcomes are not claimed equivalent. The existing below-blocker refill adaptation fills the eight initial covered-floor vacancies after settlement; reference footage still shows those cells blank after its opening tool. That gravity/refill difference remains open.

The local unaided twelve-action route /22 left differs from the reference's sixteen ordinary actions /18 left plus one owned tool. Exact RNG, cascades, refill and unspecified direct-power light priority remain unproven; scripted routes do not certify human difficulty. Earlier Review426 guided-tutorial gaps remain open. The eight-cell region, bed/cabinet placements and target totals are preserved despite these differences.

## Phone artifact and changed files

APK: `E:\HOTR_BuildTemp\Review433\GoldenHeart_GameplayReview433A.apk`; package `com.heartoftherain.review433`; label `Golden Heart - Level 23 Test`. Build SHA-256: `b72be5d88feb55d838e893ee4d1d7d2846f119e2808cb7f38e0dfc81688f18ac`. Unity Android build has zero errors or warnings. Source remains Unity2022.3.62f3; Android uses the existing qualified Unity6000.3.27f1 clone. Build settings and production guards are restored by hash. Projects, caches, logs and APKs are generated on E:.

The physical test covers a separate Android OS owned-Axe selection/target, then a fresh no-tool opening with a real OS first swipe, the remaining route through checked GameplayScreen handlers at normal speed, and retry. It must not be described as a wholly manual touch playthrough. Final installed hash, source/clone parity and manual opening are recorded in `Phone/InstalledReceipt.json`, `Findings.json` and `Comparison.html` under `Verification/Evidence/GoldenHeart/Review433`.

The final realme run passes **3,561 sampled frames**. One optional owned Axe spends stock3 to2 without a move debit. A separate fresh twelve-action route spends no tools and retains22 moves. All per-action goals, cabinet masks/HP, moves and vacancies match native. Exactly40 beds,24 lights, six cabinet openings/retirements and74 new floor cells are accounted for. Joined grass, falling leaves, floor spread, optional-tool effects, open/partial cabinets and colored goal flights are observed. Runtime errors/exceptions, retired tile/legacy obstacle draws, cabinet-bound violations, bed-mesh discrepancies, lamp-material mismatches and three-goal HUD-counter mismatches are zero. All named captures were retrieved; actual joined-bed, spreading-floor and open-cabinet phone images were inspected.

Final manual opening has34 moves,40 beds,24 lights,74 floor targets, eight floor vacancies, six closed cabinets, stock3 for all tools, zero accepted actions, no forced tool, automatic input or timeout. The main app and its saved data remain intact. Reference refill/tool-outcome limitations above remain open; a passing scripted route does not close them.

Runtime paths below are relative to `Unity/Assets/HeartOfTheRain`:

- `M47/Data/Levels/C01_L023.json`: ten corrected colors, ordinary opening, colored cabinets and timed-floor opt-ins; geometry/goals/moves/seed preserved.
- `M46/Runtime/BoardModel.cs`: validated extension of the existing colored-cabinet rule to six actors on Level23.
- `M46/Runtime/BoardPresentation.cs`: three-goal display order.
- `M47/Runtime/ConnectedGrassBed413.cs`: scoped approved green presentation on the new Level23 revision.
- `App/Profile/Runtime/VersionedLevel117.cs`, `Resources/HOTR_LegacyLevels433`: exact previous definition and same-geometry graphics binding.
- Saved-definition/native/device fixtures and `Verification/Tools/Review433`: original reference bindings, opening probe, GPU readbacks, optional owned-tool case, unaided route, regression/build/installation scripts and manual restoration.

Stop at Level23 for owner review; the main app and its profile are not replaced by this separate test package.
