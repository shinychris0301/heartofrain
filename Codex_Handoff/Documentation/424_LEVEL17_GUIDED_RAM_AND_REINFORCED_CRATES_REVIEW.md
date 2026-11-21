# Review 424 — Level 17 guided Ram and reinforced crates

17 November 2026. The owner approved Level 16 and requested the next level's phone test APK. This review covers Level 17 only; Level 18 has not started. Final B is installed on the realme in untouched manual mode for owner review.

## Reference and confirmed differences

The retained native Match Villains L017 opening and free-tool frames show nine columns, ten rows, ninety active cells, thirty moves, 29 crates, 25 persistent emitters and a 36-spirit goal. Eighteen ordinary tiles occupy the top two rows; eighteen cells below the blocked row start empty. The horizontal opening row has nine plain crates. Twenty lower crates visibly carry the reinforced stage. The free row tool settles at thirty moves, twenty crates and 36 spirits.

The old local definition had all 29 crates at one layer and automatically activated its opening Ram. Its eighteen ordinary opening colors also differed. The new definition fixes twelve visible colors, gives the lower twenty crates two layers, and waits for the player to select the free Ram and tap the highlighted row. The owner's earlier choice of Ram for the reference's row-clearing Axe is preserved; the normal project Axe still clears columns.

A separate retained Windows Level 17 run shows a nine-release spirit turn (29 to 20). Its hash-bound source crops are retained separately from the native run. The six-release ceiling is therefore removed for this new Level 17 definition, as it was for Level 16. Individual same-activation duplicate protection remains. No exact private reference refill or per-emitter algorithm is claimed.

## Implementation

- `M47/Data/Levels/C01_L017.json`: eighteen observed ordinary colors, twenty reinforced lower crates, `guidedOpeningRam: true` and the scoped uncapped spirit revision. The mask, move allowance, target row and 29/36 objectives are unchanged.
- `M46/Runtime/BoardModel.cs`: validates guided mode only for Level 17's authored row 7, exposes the pending guide state, accepts only a tap on that row while the grant is pending, and permits the existing negative release revision for this level. Wrong-row taps, swaps and ordinary stock tools cannot bypass the free action.
- `M47/Runtime/GameplayScreen.cs`: prevents automatic activation for the guided definition, routes Ram selection and target taps through the model, rejects unrelated tools while pending, hides ordinary move hints during the tutorial and resets the selection after the grant is used. Historical automatic definitions retain their old path.
- `M47/Runtime/OpeningRamGuide424.cs`: a code-native gold tool/row highlight, pointer and localized live instructions. It reuses the approved free-Hammer frame style. No new bitmap is generated. The final target uses the visible button image's center and dimensions, rather than its left-pivot transform origin.
- `Resources/HOTR_LegacyLevels424/C01_L017.json` and `App/Profile/Runtime/VersionedLevel117.cs`: preserve and resolve the exact previous definition, including automatic opening, old colors, single-layer lower crates and the six-release rule. Geometry comparison normalizes the revised seed, layer HP and scoped flags while retaining the same physical board. No asset GUID is replaced.

The existing one-shot `openingRamUsed` checkpoint receipt remains authoritative. The free action uses the model's private one-use stock, with no move or player inventory cost. Existing version-4 checkpoints represent both pending and consumed grant state; a restored consumed grant cannot be claimed again. The guide's selection stage is presentation state and does not grant inventory or mutate rewards.

The old local refill seed 36002 produced an extra spirit release after the corrected top colors. A measured candidate search selected **36005**, preserving the reviewed 30/C20/G36 free-action checkpoint. This is authored local refill behavior, not reconstruction of the reference random generator or a guarantee for all attempt-derived refill seeds.

The approved project reinforced/plain crate bodies, falling debris, Ram effect, cream/teal/gold chest, open lid, large rising spirit and final emitter fade are reused. The reference's horizontal wooden reinforcement is represented by the already approved project metal strap; literal artwork parity is not asserted.

## Verification

Native Unity 2022.3.62f3 passes **1,063 assertions**, three real GPU body-stage probes and zero engine errors. Tests include exact eighteen-color initialization without palette repair, opening vacancies, all 29/36 targets, twenty reinforcement stages, free action at 30/C20/G36, no stock cost, wrong-target/bypass rejection, pending/consumed checkpoint restores, duplicate-grant rejection, retained historical definition/graphics, uncapped contacts and complete ordinary play. Every settled action fills all ninety cells inside the mask and restores its checkpoint exactly.

The checked unaided route uses ten board moves after the free Ram and leaves twenty moves. Exactly 29 crates, twenty reinforcement stages, 36 spirits and 25 emitters clear once. Maximum local command release is twelve spirits. Regressions pass: Level 16 **684**, Level 12 free-Hammer/bar board **1,154**, historical definitions **765**. The complete QA host compiles before Android packaging.

Physical preflight A passed the tutorial, full clear and retry with zero audited runtime/counter/bounds faults, but visual review found that the tool highlight used the button's left-pivot origin. That capture is retained under `PreflightA`; final B corrects the target to the visible image center and sizes the frame from that image. Final B passes the complete physical run and its centered highlight is verified in the actual phone capture.

## Remaining limits and scope

The native reference uses nineteen regular board moves plus three additional owned row tools; the separate older Windows run uses 26 regular moves. The local ten-move route is an assisted diagnostic with no paid tools or starting powers, not a human difficulty measurement. Later refills, crate-contact/gravity details, exact effect timings and complete visual tutorial parity remain open.

Source remains Unity 2022.3.62f3. Android uses the existing qualified Unity 6000.3.27f1 clone. Projects, caches, logs and APKs are on E:. No backend/catalog deployment, production APK, main-profile mutation, billing or advertisement certification is included.

## Final physical qualification and delivery

Final B builds with zero errors and warnings. The realme run passes **3,669 sampled frames**. Fresh Android OS taps select the Ram, test the wrong row and activate the highlighted row; another OS gesture starts ordinary play. The remaining checked-handler commands run at normal playback speed. All ten per-action move/crate/spirit/box counters match native. Exactly one free Ram removes nine plain crates and settles at 30/C20/G36 without changing any of the four player tool stocks.

The complete clear removes all 29 crates, exposes twenty reinforcement stages, collects 36 spirits and retires all 25 emitters once. It leaves twenty moves and all ninety cells filled. The phone samples 3,331 reinforced-crate frames, 2,785 plain-crate frames, 1,483 crate-debris frames, 92 Ram frames, 430 open-box frames, 491 spirit-flight frames and 21 final-retirement frames. Managed errors/exceptions, forbidden regular tile draws, body-center bounds violations and HUD mismatches are all zero. Retry restores the untouched pending guide, eighteen ordinary tiles, eighteen empty cells, 29 crates and 36 spirits.

- APK: `E:\HOTR_BuildTemp\Review424\GoldenHeart_GameplayReview424B.apk`.
- SHA-256: `742b749883e93f2ec33b5ee7ce3c30f6e505e6658624a589940c166bca3cffc6`; the installed APK hash matches exactly.
- Package: `com.heartoftherain.review424`; label **Golden Heart - Level 17 Test**; QA version `0.9.170-review424`, code 1, signed with its isolated E: debug keystore. This is not a production RuStore upload.
- Final owner state: fresh manual Level 17, thirty moves, 29 crates, 36 spirits, zero accepted actions, waiting for free Ram selection. No automatic moves or testing timeout; a reset control is available.
- Approved previous package `com.heartoftherain.review423` is uninstalled. The main `com.heartoftherain.game` app remains installed and its profile is untouched.

Evidence: `Verification/Evidence/GoldenHeart/Review424/Comparison.html`, `Findings.json`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json`, `Phone/CleanupReceipt.json` and the `Regressions` folder. Stop at Level 17 for owner findings review; Level 18 has not started.