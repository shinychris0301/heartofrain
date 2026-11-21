# Level40 — rightward seals, crates and soil

Level 40 review — rightward Guardian Seals, reinforced crates and soil

Owner approved Level 39. The retained Level 40 has 9 columns × 10 rows / 84 active cells, 18 moves, 28 reinforced crates, two three-hit seals and 28 protected soil cells. Seed, mask, obstacle anchors and goals are unchanged.

Fixed the inactive beam path for left-mounted seals: an opt-in version now sends red threads rightward, consumes falling power-ups at their first crossing without firing them, and uses the approved absorption burst, short hit-pause and falling wood. Levels 30/35 retain their leftward rules. Reused approved two-stage crate art and connected brown soil/crumbs; soil counters wait for the destroyed crate body to retire. Mapped 42 clean native colors, retained ten extra-lane colors and removed the timed event orb. No stock tools or event grant added.

Native Unity2022: 2810 checks, three actual GPU stage samples, zero errors; all 27 targeted regressions pass. Android build: zero errors/warnings. Realme: 2226 audited frames, actual OS outside-mask rejection and first swipe, remaining normal-speed checked handlers, complete clear in 6 moves / 12 left and retry. Exactly 56 crate contacts, six seal contacts and 28 soil cells; 1 falling-power absorption(s), 27 burst frames and 16 hit-pause frames. Zero audited runtime, HUD, terrain, material, bounds or text faults. Installed APK hash, predecessor resource and fresh manual opening verified. Approved QA39 archived/uninstalled after qualification; main app337/0.9.170 and its data preserved.

Limits: native8-column/74-cell board differs from this approved9-column adaptation. Native17-move clear used a timed orb andtwo owned Hammers; local6-move scripted clear is not human balance or exact parity. Later RNG/contact/refill/audio, main-game integration and earlier Review426 tutorial gaps remain open. Level40 IN_REVIEW. Level41 not started.

APK: E:\HOTR_BuildTemp\Review452\GoldenHeart_GameplayReview452A.apk
SHA256: 38f5dbcc0f69674400058e7cef5f8c5bc7ef9d6e5c940cf7201ca2260b53c1ca

Changed runtime/data files: `M46/Runtime/BoardModel.cs`, `M46/Runtime/LaserBarrier401.cs`, `M46/Runtime/BoardPresentation.cs`, `M48/Runtime/GuardianSealPresentation442.cs`, `M47/Runtime/GameplayScreen.cs`, `M47/Runtime/PlaybackPreparationJob79.cs`, `App/Profile/Runtime/VersionedLevel117.cs`, `M47/Data/Levels/C01_L040.json`, `Resources/HOTR_LegacyLevels452/C01_L040.json`. New native fixture: `LevelForty452Verification.cs`; reproducible QA tools: `Verification/Tools/Review452`.

Evidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review452/Comparison.html), `NativeChecks.json`, `RegressionSummary.json`, `SourceCloneParity.json`, `DefinitionDiff.json`, phone reports and build receipt.
