# Level 26: continuous emerald grinders and the Rocket opening

17 November 2026. Owner clarified approval of **Level 25** and requested the next phone test. This review covers **Level 26 only**. State: **OWNER APPROVED on 17 November 2026**. Superseded by qualified Level27 Review438; original qualification follows. The installed APK hash is verified. Fresh manual Level 26 remains ready with 21 moves, six authored Rockets, 39 crates, six pillars, 97 floor targets, all tool stocks at 3, and zero accepted actions. There is no automatic play or timeout. QA435 was removed after its report was archived. Main installed game/profile, backend catalog and RuStore release remain untouched.

The interrupted Level27 draft was preserved at E:\HOTR_BuildTemp\Review436\DeferredSource, and its runtime changes, level JSON and active draft fixtures were removed from this candidate before Level26 work began. The Level27 JSON is verified against the exact pre-draft copy. It was not installed on the phone. Future work must reapply only its specific changes atop the newer reviewed source, rather than restore old shared files wholesale. See Review436/DeferredStatus.json.

## Opening and reference

Reference: Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L026.json. Opening, first-before/after, later and terminal captures are hash-verified in Verification/Evidence/GoldenHeart/Review437/Reference/Receipt.json.

Retained the exact full nine-column, eleven-row /99-cell board, 21 moves, all six authored Rocket positions and axes, 39 crates, six emerald pillars and 97 floor targets. The opening has no regular gems. Three horizontal and three vertical Rockets are authored board occupants; they are not selected player starting boosters and spend no inventory. Four outer rods have nine sections, two inner rods have eight, for 52 total sections. Two covered floor cells below the shorter rods begin vacant. Crate durability stays at 12 double-layer and 27 single-layer pieces, totaling 51 layers.

Seed58229 was selected by a 128-seed first-action check. An ordinary center Rocket tap leaves **20 moves /six crates /six pillars /97 floor targets**, with all **52 sections** and the original pillar heights intact. The remaining six plain crates are on the bottom row. This matches the retained first reference checkpoint without the extra pillar contacts produced by seed58226. Refill colors themselves are not certified identical.

## Changes

- Enabled the approved continuous-rod renderer on new Level26 definitions with floor transport2. Rods crop their texture as the tip retracts into a fixed grinder; the bitmap is not stretched to each remaining height. All six anchors, lengths and native artwork/GUIDs remain intact.
- Reused moving green grinder chips, board masks and finite debris lifetimes. The old shaft, cap and shatter draws do not flash during damage. Rods and bases retire together. One activation crossing all shared cells removes only one section from that pillar.
- Applied the reviewed floor transport2 timing. Covered contacts propagate along outgoing paths, without retroactively painting earlier ray cells. HUD goal order remains crates, pillars, floor.
- Preserved exact predecessor JSON in HOTR_LegacyLevels437 and hash-based model/graphics recovery in VersionedLevel117. Historical attempts retain their old floor and pillar-rendering rules and saved RNG. The seed difference is excluded only from geometry comparison, not rewritten into the saved model. Older pre-integration Level26 art/model remains available too.
- Updated the original Level11 renderer-scope test to include reviewed Level26 while continuing to reject unrelated levels. The Seeker bounds fixture now checks the approved open-box retirement effect, its mask and expiry instead of an obsolete burst name; runtime Seeker code was not changed.

## Verification

Source Unity2022.3.62f3 passes **3170 checks /608 GPU pixel samples**, zero engine errors. Tests cover the 97-piece opening, six authored Rockets, all goals, full-height surface/mask, shared-hit deduplication, exact checkpoints, previous-version recovery and known-family tutorial suppression. GPU renders at four damage states verify six fixed bases, uninterrupted rods, uniform horizontal/vertical texel density, correct bounds and simultaneous retirement. Both eight- and nine-section rods are sampled. Compiled playback checks old-art suppression, masks and three-goal order.

The unaided route clears in **13 ordinary actions /8 moves left**. Exactly 39 crates, 51 crate layers, 52 pillar sections, six pillar objectives and 97 newly covered floor cells settle once. All settled positions remain inside the board with four approved regular colors. No tools, continue, main inventory or profile mutation is used.

Regressions pass: **Legacy26 46, Level25 6791, Level11 2084, Floor 2204, SeekerBounds 241, Intro 755, SavedDefinitions 783**. Source engine is unchanged. Android uses the existing qualified Unity6 clone, with **zero build errors /0 warnings**. Build settings and production guards are restored by hash. Generated projects, caches, logs and APKs stay on E:.

Physical realme passes across **3953 audited frames**: actual Android first Rocket tap, remaining ordinary GameplayScreen handler inputs at normal playback speed, full clear and retry. Every per-action move count, goal, section total, pillar height and vacancy count agrees with native. Rocket, crate/debris, rod/grinder, retraction/chip and floor phases are observed. Audited runtime errors/exceptions, retired regular colors, legacy pillar draws, mesh, bounds and HUD mismatches are zero. This is not a wholly manual touch playthrough or a human difficulty certification.

The first phone run cleared all objectives without runtime errors but the harness's Rocket phase assertion inspected the composite step's absent direct plan. It therefore reported zero Rocket frames and withheld retry qualification. Final B instead detects actual original Rocket Flight draws from presentation history; the native fixture independently samples them before the Android build. The final phone run and retry are required to pass this corrected assertion. Gameplay data and production runtime code are unchanged between A and B.

Installed package: **com.heartoftherain.review437**, label **Golden Heart - Level 26 Test**. APK: E:\HOTR_BuildTemp\Review437\GoldenHeart_GameplayReview437B.apk. SHA-256: dd5e2a7b0700c471c0a328c7bd4f446e5aa5241c79e9f9ebb9c6213c2df034d9.

## Remaining differences

The first goal counters, pillar heights and bottom-row crates match the reference; subsequent refill colors and exact cascades remain unverified. The local below-blocker refill fills the two covered vacancies after settlement, while the reference first frame still shows them empty. Their covered-floor state remains intact.

The retained reference uses 14 ordinary actions and one owned tool, finishing with seven moves. The local route uses 13 actions/eight left without tools. These assisted traces do not establish human difficulty equivalence. Exact later RNG, gravity, cascade, sound and animation timing parity remain open. Earlier Review426 tutorial gaps remain open. Native mask flags/GPU body samples and device bounds checks do not independently certify every clipping edge.

Evidence: Verification/Evidence/GoldenHeart/Review437/Comparison.html, Findings.json, NativeChecks.json, Phone/DeviceChecks.json, Phone/InstalledReceipt.json and Phone/CleanupReceipt.json. Build, source, opening-probe, device, handoff and regression tools are retained in Verification/Tools/Review437 and Unity/Assets/HeartOfTheRain/Verification/Editor.