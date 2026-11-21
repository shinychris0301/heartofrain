# Level 20: three-color treasure vault

Owner subsequently approved Level20. Review431 provides the next separate Level21 preview; after verifying that replacement, the approved Level20 test package was removed and its manual report archived. This review's original results below are retained.

17 November 2026. The owner approved Level 19 and requested the next separate phone APK. Level 20 is now IN_REVIEW on the realme; Level 21 has not started.

## Reference and preserved opening

The hash-verified Level 20 reference shows a full nine-column / eleven-row board, 31 moves, thirty leaf-bed cells and fifteen ordinary opening tiles above a nine-by-six safe. Goals are thirty-two spirits, thirty-five coins, thirty beds and eighty floor cells. The safe requires ten red, ten yellow and ten green collected tiles. Existing HOTR identities are Heart, Sun and Leaf. All geometry, opening colors, phase quotas, target totals and the nineteen deferred emitter positions are preserved.

Provenance: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L020.json` and `Verification/Evidence/GoldenHeart/Review430/Reference/Receipt.json`. Reviewing the retained move-12 capture establishes that the safe is already open at nineteen moves, with twenty-nine coins and twenty-seven spirits remaining. The older summary's move-13 checkpoint alone did not isolate this opening-turn behavior. Both original captures remain retained.

## Corrections

- Extended the approved wood/teal/gold safe presentation to the nine-by-six footprint. Only plain material spans extend; corner caps, trim and central details retain their original texel density. Two doors fold aside while the fixed frame remains.
- Centered the one live lock marker at cell `(4, 2.5)`. Its displayed state now follows actual red10 → Sun10 → Leaf10 contacts instead of the previous two-phase presentation rule or a settled-state jump.
- Enabled the approved connected grass-green bed surface, matching goal icon and falling-leaf effects. The purple spreading floor remains a separate objective and uses the approved version-2 contact-timed transport.
- Ordered the four HUD goals as spirits, coins, beds and floor, matching the reference.
- Added `safeRevealContactVersion=1` only for this Level 20 revision. Newly revealed coins can respond during the opening turn, as the reference shows. Same-activation deduplication remains. Earlier saved attempts retain the original whole-turn shield.
- Retained the exact predecessor JSON in `Resources/HOTR_LegacyLevels430/C01_L020.json`, with explicit saved-definition/graphics resolution. Unknown definitions are still rejected.

A bounded 128-seed probe found twelve candidates matching the first reference swipe without changing any of the fifteen opening colors. Local seed 36023 reproduces thirty moves / thirty-two spirits / thirty-five coins / twenty-three beds / eighty floor cells / Heart7. This is a local refill candidate, not the reference RNG. Home attempts may use attempt-specific seeds, so the authored first-checkpoint match is not a universal promise.

The existing six-spirit release ceiling is unchanged. The retained Level 20 captures do not isolate an exact alternative per-turn rule; this remains a reference-parity gap rather than a newly asserted reference rule.

## Qualification

Native Unity 2022.3.62f3 passes **7,163 checks and eight GPU readbacks**, with zero engine errors. Tests cover all three lock phases, contact-timed marker state, exact checkpoint round trips, protected predecessor behavior, opening-turn coin contact and duplicate-contact rejection, one-time payload creation, bounded nine-by-six meshes, native-scale trim, full door duration, all goals and four-color ordinary refills. The ordinary route retains seventeen moves after fourteen actions. Its compiled door opening spans thirty-three native samples at sixty samples per second.

Regressions pass on the final source: Safe10 **829**, vault15 **1,340**, purple casing19 **4,275**, and saved definitions **765**. The Safe10 fixture's old assertion that only Levels 10/15 could use the approved presentation was updated to include the explicitly reviewed Level 20; its remaining behavior, GPU and badge checks are unchanged. Initial failed assertions and the pre-contact-fix report are retained under `Diagnostics`.

Final B builds with **zero Unity errors and warnings**. The realme RMX3938 passes a fresh Android OS opening swipe, then a fresh ordinary route through checked GameplayScreen handlers at normal playback speed, and retry. This is not a wholly manual touch playthrough. All per-action move, goal, emitter and lock counters agree with native.

Across **3,851 sampled frames**, the audit sees red, Sun and Leaf phases, twenty-one opening-door frames, connected beds, falling leaves, emitter reactions, spirits and retirement. Exactly thirty-five coins and nineteen emitters reveal once; all thirty-two spirits, nineteen retirements and thirty bed removals are accounted for. On the opening turn, the coin counter reaches thirty-four, exercising the corrected contact behavior. Runtime errors, exceptions, retired-tile draws, body-bound violations, mesh mismatches, centered-lock position/state mismatches and four-goal HUD mismatches are zero. Tool stock is unchanged, and retry restores all four initial goals and the closed red10 safe.

The installed APK hash is verified. `Golden Heart - Level 20 Test` is left at a fresh manual opening with 31 moves, no accepted actions, automatic input or timeout. After the owner reconnected the phone, all device input targeted only this package. The dedicated emulator was briefly started while the phone was absent, then closed before the phone run; no emulator qualification is claimed.

The approved Level 19 QA package was removed after the replacement was qualified, with its manual report archived. The main game/profile, backend catalog and RuStore release are untouched.

- APK: `E:\HOTR_BuildTemp\Review430\GoldenHeart_GameplayReview430B.apk`.
- Package: `com.heartoftherain.review430`.
- SHA-256: `a28a942c537a7d2972c73e31fac11cebe1ea2177466f494717101690dc157980`.
- Evidence: `Verification/Evidence/GoldenHeart/Review430/Comparison.html`, `Findings.json`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json`.

## Changed files and remaining boundaries

Runtime paths below are relative to `Unity/Assets/HeartOfTheRain`:

- `M47/Runtime/SafePresentation416.cs`: nine-by-six mesh and marker geometry, three-phase visible state.
- `M47/Runtime/ConnectedGrassBed413.cs`: scoped Level 20 renderer/effect binding.
- `M46/Runtime/BoardPresentation.cs` and `M47/Runtime/GameplayScreen.cs`: scoped four-goal order.
- `M46/Runtime/BoardModel.cs`, `M48/Runtime/SafeCoinRules280.cs`: validated opening-turn contact opt-in.
- `M47/Data/Levels/C01_L020.json`: current floor/contact revisions and qualified seed.
- `App/Profile/Runtime/VersionedLevel117.cs`, `Resources/HOTR_LegacyLevels430`: exact predecessor retention.
- Native/device fixtures and `Verification/Tools/Review430`; the Safe10 fixture's presentation-scope assertion.

Approved artwork and existing asset GUIDs are preserved. Source remains Unity 2022.3.62f3; Android uses the existing qualified Unity 6 clone. Generated projects, caches, logs and APKs stay on E:. Build settings and production guards are restored to their original hashes.

The reference used thirty-three board moves, an owned Hammer and a 900-coin continue, leaving three moves. That assisted route is not a human difficulty benchmark. Later contact/refill/cascade equivalence, exact hidden pre-reveal behavior and human balance remain open; the fourteen-action local clear does not certify those. Earlier Review426 tutorial gaps remain open. No new first-obstacle tutorial is inserted at Level 20 for these previously introduced families.
