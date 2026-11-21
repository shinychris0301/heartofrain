# Level 18: Spirit Boxes and connected green beds

Review429 follow-up: the owner clarified that the Level19 emerald casings should reuse Level13 purple. The purple replacement passes native/physical checks and stays installed in fresh manual mode. The old QA427/428 packages were removed after archival; the main app/profile is unchanged. See 429_LEVEL19_APPROVED_PURPLE_CASINGS.md.

Owner approved Level 18 on 17 November and requested Level 19. During that review the owner queried the cover color; the explicit grass-green mapping and reference purple difference are documented in Review428. The old Level18 QA is temporarily retained for comparison.

17 November 2026. The owner approved Level 17 and requested the next level. Level 18 is now qualified and IN_REVIEW on the physical phone; Level 19 has not started.

## Reference and preserved configuration

The retained Level 18 manifest and captures show an L-shaped 9-column / 11-row board: all nine columns in the upper five rows, and only the left five columns in the lower six rows. This is 75 active cells and a 24-cell lower-right void. There are thirty moves, twenty persistent Spirit Box emitters, a thirty-five-spirit quota, forty-five one-hit beds, and ten ordinary opening tiles in the bottom-left two rows. These geometry, counts, goals and opening colors already match and are preserved.

Reference: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L018.json`. Hash-verified copies and provenance are in `Verification/Evidence/GoldenHeart/Review427/Reference`. The reference shows no new opening tutorial for these already introduced obstacles, so no repeated first-obstacle modal is added.

## Corrections

1. Level 18 was excluded from the approved connected grass-bed renderer. It now reuses the same joined green bed region, matching objective icon and falling leaf debris as the approved earlier levels. It does not introduce new artwork or change the bed's one-hit adjacent-match/power contact role.
2. The old six-spirit ceiling is contradicted by the reference: the capture after move five shows 25 moves / 34 spirits, while the settled capture before move seven shows 24 moves / 14 spirits. Thus the intervening ordinary turn released twenty spirits. Only the new Level 18 definition opts into the already implemented uncapped release revision. Duplicate contacts from one activation remain deduplicated; all emitters still retire only when the shared quota reaches zero.
3. The previous local seed 36018 leaves forty-two beds after the observed first swipe; the reference leaves forty-one. A bounded probe of 128 seeds found ten local candidates preserving all ten opening colors and matching 29 moves / 35 spirits / 41 beds. Seed 36032 was selected and qualified. This is an authored local refill candidate, not a reconstruction of the reference RNG or later cascades. The Home flow may supply attempt-specific seeds, so this first-counter match is not a universal promise across player attempts.

The exact previous Level 18 JSON is retained under `Resources/HOTR_LegacyLevels427/C01_L018.json`. Versioned resolution keeps its old seed and six-release rule for saved attempts. Graphics comparison normalizes only the newly revised seed/rule fields for this level; unknown board configurations are still rejected.

## Changed files

- `M47/Data/Levels/C01_L018.json`: release-rule opt-in and local seed 36032.
- `M46/Runtime/BoardModel.cs`: allow the existing uncapped rule only for Level 18 in addition to the previously approved Levels 16/17.
- `M47/Runtime/ConnectedGrassBed413.cs`: include Level 18 in the approved renderer/effect binding.
- `App/Profile/Runtime/VersionedLevel117.cs`: exact predecessor lookup and geometry normalization for Level 18.
- New immutable predecessor JSON plus native/device test fixtures and scripts under Review427.

Paths above are relative to `Unity/Assets/HeartOfTheRain` unless otherwise indicated. Existing asset GUIDs and source metadata are preserved. No backend catalog, installed main-app profile, shop transaction or release version is changed.

## Qualification so far

Native Unity 2022.3.62f3 passes **1,761 assertions and 138 GPU samples**, with zero engine errors. Checks cover exact mask/void, ten opening colors, fixed emitter ownership, one-activation deduplication, quota retirement, old-version six-release preservation, per-action checkpoint restoration, native body textures, grass coverage/color, transparent void and opaque joins, timed mesh coverage, debris binding and bounded goal counters.

The ordinary route starts with the observed reference swipe and clears both goals in eleven moves with nineteen remaining. It collects exactly thirty-five spirits, forty-five beds and twenty emitter retirements; its largest ordinary release is fourteen. The recorded reference clears in ten moves with twenty remaining. Later refill/contact/cascade parity and human difficulty are still open.

Regressions pass: Level 12 (1,154), Level 16 (684), Level 17 (1,063), and exact saved definitions (765). Level 33's separate ten-release ceiling is exercised by the unchanged Level 16 regression. Earlier tutorial gaps reported in Review426 remain open; no claim is made that they were fixed here.

## Physical qualification and installed preview

The final A APK builds with zero Unity errors and warnings. On the realme RMX3938, the reference opening swipe is dispatched through Android OS input and gives 29 moves / 35 spirits / 41 beds. A fresh board then clears through checked GameplayScreen handlers at normal playback speed in eleven moves with nineteen remaining; this is not represented as a wholly manual touch playthrough. Retry restores the complete 30-move / 35-spirit / 45-bed opening with twenty emitters and unchanged tool stock.

Across **2,629 sampled frames**, the audit observes 1,434 connected-grass frames and 987 leaf-effect frames, all thirty-five spirit collections, forty-five bed removals and twenty emitter retirements. Runtime errors, exceptions, retired/old artwork draws, fixed-body bounds violations, timed bed-mesh mismatches and both-goal HUD mismatches are zero. The largest ordinary release is fourteen. Existing lid, spirit-flight and retirement phases render independently; no repeated first-obstacle tutorial appears.

The installed APK hash is verified, and `Golden Heart - Level 18 Test` remains open at an untouched manual opening with no automatic input or timeout. The phone switched to another project preview during the build; no input was sent into it. After the owner replied that the phone was ready, the explicit intent launched our own package and the Android gesture dispatcher verified its focus. The dedicated emulator was briefly started while waiting and then closed without running the candidate; no emulator qualification is claimed.

The approved prior Level 17 preview (`com.heartoftherain.review425`) was removed only after the new manual Level 18 installation was verified. Its completed owner play is retained in `Review425/Phone/OwnerPlayApproved20261117.json`. The main installed game and saved progress remain untouched.

- APK: `E:\HOTR_BuildTemp\Review427\GoldenHeart_GameplayReview427A.apk`.
- Separate package: `com.heartoftherain.review427`.
- SHA-256: `73107e2cba30803f9df7330d40869632e95f7e2c92add313dc23dd0a33299f2e`.
- Evidence: `Verification/Evidence/GoldenHeart/Review427/Comparison.html`, `Findings.json`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json`.

Android uses the existing qualified Unity 6 clone while the source project remains Unity 2022.3.62f3. All build work, generated cache, logs and APKs use E:. No RuStore publication or hosted catalog switch is performed. Await the owner's Level 18 review before proceeding to Level 19.
