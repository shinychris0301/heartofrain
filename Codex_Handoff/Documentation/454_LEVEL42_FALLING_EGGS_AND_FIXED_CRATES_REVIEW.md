# Level42 — falling eggs and fixed plain crates

Level 42 — falling eggs and fixed plain crates

Level 41 is approved. Level 42 keeps the full 9-column × 10-row board, 90 active cells, 16 moves, 40 eggs, 40 crates and seed 358042. All ten ordinary opening colors now match the clean reference attempt. Three powers selected from owned inventory in a separate assisted retry have been removed from the default opening.

The right-hand plain wooden crates now break with one hit and stay fixed. The left-hand eggs fall into cleared spaces and cannot be swapped. Refill enters from above the top edge or through an open diagonal path; it is never created below a fixed obstacle. A sealed pocket may remain empty while crates block every valid entry. Such pockets are visible in the reference. Native verification independently checks reachability for every vacancy and requires all 90 cells to fill after the obstacles are gone.

Approved ivory/gold/purple egg artwork, cracked shells, six fragment resources and plain wooden crate art are retained. Level 42 now uses the approved Level 41 shell motion: wider bilateral spread, independent rotation, a longer fall and later fade. The mean shell drop between 0.12 and 0.86 seconds is 2.22 cells; wood drops 1.71 cells in its corresponding test. Stationary impact accents retire before 0.6 seconds, and fragments retire completely. Both kinds stay clipped to the board. Assets are warmed before the first hit. The header presents egg then crate objectives, matching the reference.

Eggs and crates have already been introduced, so Level 42 does not repeat a tutorial. The exact prior definition preserves its three starters, two-hit falling crates, fixed eggs and previous refill for saved attempts. The older pre-integration definition also remains recoverable. Approved Level 41 is unchanged.

Verification: 3781 native Unity2022 checks, four actual GPU stage captures and zero engine errors. All 29 regression suites pass. The Android test build has zero errors and warnings. Physical realme: 3250 audited frames; actual Android outside-board rejection and first vertical swipe, then normal-speed GameplayScreen handlers for the remaining checked route. All 40 eggs and40 crates cleared in 8 moves with 8 left, without spending inventory. Retry passed. There were 24 egg motions, 1018 shell frames, 214 late shell frames and 1192 wood frames; zero audited runtime, HUD, material, bounds or text faults. The installed APK hash, prior resource and untouched fresh manual 42 opening were verified. The approved Level 41 QA app was archived and removed. Main app 337 / 0.9.170 and its saved progress remain intact.

The first damage wave clears exactly six eggs and six crates (40 to34 for each goal), matching the reference. This is verified in the model and the phone recording. After refill, additional local matches leave28 eggs and 21 crates; the settled reference remains at 34/34. This remaining gap starts after the matching first contact. Exact random refill and subsequent cascade/contact priorities and power births remain unverified.

The clean native attempt failed after 16 initial plus 5 Continue moves. Its successful retry used three selected owned starters and owned tools, clearing in 11 board moves with 5 left. These separate attempts cannot be merged or compared to our automated eight-move no-stock clear as proof of human balance. Audio and human difficulty remain unverified. Source checks use Unity2022; the Android preview uses the previously qualified Unity6 clone. Isolated preview testing is not main-app integration. Earlier Review 426 tutorial gaps remain open. Level 42 awaits review; Level 43 has not started.

APK: E:\HOTR_BuildTemp\Review454\GoldenHeart_GameplayReview454A.apk
SHA256: f319d0d7caf4af57f7e2286e6960ae0de3534d06d1f8a32631184523a0c5baae

Changed source files: `M47/Data/Levels/C01_L042.json`, `App/Profile/Runtime/VersionedLevel117.cs`, `Verification/Editor/VersionedLevel117Verification.cs`, `M46/Runtime/BoardPresentation.cs`, `M47/Runtime/GameplayScreen.cs`; new exact predecessor resource and metas, `LevelFortyTwo454Verification.cs`/meta and `Verification/Tools/Review454`. Approved artwork/GUIDs are retained.

Evidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review454/Comparison.html), `ReferenceReview.json`, `NativeChecks.json`, `RegressionSummary.json`, `SourceCloneParity.json`, `DefinitionDiff.json`, phone/build receipts.
