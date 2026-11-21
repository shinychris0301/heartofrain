# Review 421 — Level 14 opposing covered pillars

17 November 2026. The owner approved Level 13 and requested the next level and a test APK on the phone. This review covers Level 14 only. Level 15 has not started.

## Reference and corrections

The retained native Match Villains L014 manifest and hash-verified opening show a full 9-column, 11-row board, 27 moves, two whole-crystal objectives, 66 flower-bed cells, and eleven ordinary tiles in the right column. The left pillar has its grinder at the top; the center pillar has its grinder at the bottom. The next two reviewed frames show the center casing cracked, then removed to reveal green, while the opposite casing retains its own state. The native recorded run used seven accepted moves and ended with 20 remaining; the older Windows-only review was a different run.

The previous local Level 14 represented these objects as two ordinary purple eleven-section crystals, both anchored at the bottom. The new definition gives each its own two casing layers and a full eleven-section green core. The left anchor is now `(0,10)`, pointing downward; the center anchor remains `(4,0)`, pointing upward. First contact cracks only that owner's casing; second contact removes that casing without shortening the core. Subsequent contacts retract the free end toward its fixed grinder. Only final whole-core removal changes the crystal objective. Existing per-activation shared-owner deduplication is retained.

All eleven observed opening colors, the 99-cell mask, 27 moves and 2/66 objectives are retained. The deterministic candidate refill seed is now **423951**. It was selected from measured candidates to reproduce the observed first upward right-column swap `(8,7) → (8,8)`: 26 moves, 45 beds, both full cores and only the center casing cracked. This is authored local refill behavior, not a reconstruction of the source title's private random generator or later board states.

## Model, visuals and tutorial

- `M46/Runtime/BoardModel.cs` and `M48/Runtime/AdvancedObstacleRulesPure.cs` allow the scoped Level 14 covered/inverted setup. Shared member creation, validation and free-end removal now respect the vertical reverse direction. Other levels retain their authored orientations.
- `M46/Runtime/EmeraldColumns417.cs`, `M48/Runtime/AdvancedObstaclePresentationPure.cs` and `M46/Runtime/BoardPresentation.cs` select the approved continuous green rod, casing and independent falling chips for this Level 14 definition. Cover clocks retain Review 420's per-owner compiled transitions. The top grinder emits falling core chips downward into the board.
- `M47/Runtime/EmeraldColumnVisual417.cs` and `EmeraldSleeveGeometry419.cs` support 0°, 90°, −90° and 180° poses. The casing retains its native endcaps and bevel width; its smooth middle fills the long bank. Rod artwork uses the existing equal texel density and tip-preserving cropping, rather than scaling a short crystal over eleven cells. All visible components remain within the board bounds.
- `ConnectedGrassBed413` is enabled for this definition, carrying forward the approved connected grass-green design, matching objective icon and falling leaf debris. The reference's purple foliage is deliberately represented by the owner's approved green bed style. No new artwork was generated and no existing asset GUID was changed.
- `GameplayScreen` binds the two pillar meshes and the connected bed renderer. The new five-language tutorial explains the two casing hits and top-left grinder. Both introduction selection overloads include it; it remains readable for seven foreground seconds and does not repeat on retry, completed replay or a previously started attempt.

The exact previous JSON is retained at `Resources/HOTR_LegacyLevels421/C01_L014.json` with a separate asset identity. `VersionedLevel117` resolves it by its exact hash. Geometry comparison normalizes the scoped orientation, casing/refill flags and refill seed, since the occupied opening cells and board mask are unchanged. Old attempts keep their earlier rules and rendering; new covered attempts use the existing checkpoint version 7. Sealed-segment refill is enabled for the new definition so cells freed below the inverted pillar refill correctly.

## Verification

Native Unity 2022.3.62f3: **2,260 assertions**, six real GPU pixel probes and zero engine errors. Checks cover independent casing contacts on both owners, same-activation deduplication across eleven members, unchanged core/goal/footprint during casing damage, every HP retraction direction, bounds at each stage, exact checkpoint restoration, 66 connected beds, historical definition resolution, the first observed gesture checkpoint and a complete ordinary-action clear.

Regressions pass: Level 13 casing isolation **5,330** checks including 32 GPU probes; Level 12 **1,154**; saved definitions **765**; introduction rules and timing **755**. The introduction regression initially caught the missing Level 14 addition in the campaign-derived overload; both overloads were corrected and the final regression passes.

Final C physical realme RMX3938: **4,130 sampled frames**, four isolated Hammer contacts across the two casings, a separate fresh Android OS opening swipe, a fresh six-action checked-handler clear at normal playback speed, and retry. The route clears four cover layers, 22 core sections, two whole pillars and all 66 beds exactly once, leaving 21 moves. Tool stock remains unchanged on the ordinary route, and all 99 cells refill after each settlement. Casing phases, old assets, mesh counts, board bounds and HUD counters have zero violations; managed errors and exceptions are zero. The final run observes 1,135 leaf-debris frames, 298 casing-chip frames and 723 core-chip frames. Screenshots were inspected, including the readable Russian introduction and fresh manual opening.

The first phone preflight B completed the same clear without a gameplay error, but its audit searched for `violet_1` at the leaf-effect layer instead of the actual `grassLeaf413` draw key. Its failed audit report is retained in `PreflightB/Phone`. Final C corrects that detector and passes the complete run and retry. No runtime behavior was changed to satisfy the detector.

The diagnostic six-action clear and the retained reference seven-action clear are assisted verification routes, not human difficulty measurements. Exact later refill, power-birth, tutorial choreography and difficulty parity remain unverified. This is an isolated Level 14 preview; main-app navigation, billing, ads and hosted services were not retested in this component review.

## Installed artifact and retention

- App: **Golden Heart - Level 14 Test**; package `com.heartoftherain.review421`.
- APK: `E:\HOTR_BuildTemp\Review421\GoldenHeart_GameplayReview421C.apk`.
- Version: `0.9.170-review421`, internal code 1, separate E: QA certificate.
- SHA-256: `7968c5c18b3818731fdf4ab231575b652fbcebfba83e06e84006e7725d65997a`.
- Android build errors/warnings: **0 / 0**.
- Evidence: `Verification/Evidence/GoldenHeart/Review421/Comparison.html`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Findings.json`.

The exact installed APK hash is verified. The phone is left at an untouched manual Level 14 board with no automatic input or timeout; its restart button restarts this test level. The owner-approved Level 13 preview (`review419`) was uninstalled. The main production app/profile, default emulator, hosted catalog and backend were not changed. Source remains Unity 2022.3.62f3; Android uses the existing qualified Unity 6000.3.27f1 clone, whose temporary build guards/settings were restored to their original hashes. All project/build/cache/log/APK work is on E:.

Automatic approval review rejected removal of the two superseded local A/B APK files with “blocked by policy.” They remain at `E:\HOTR_BuildTemp\Review421\GoldenHeart_GameplayReview421.apk` and `GoldenHeart_GameplayReview421B.apk`. Final C and the curated evidence are retained. No deletion policy was changed or bypassed.

Await owner review of Level 14 before advancing to Level 15.
