# Level 4: power-up pickup and timed floor spreading

16 November 2026. The owner reported that a power-up crossing the purple floor did not start spreading it from the contact point. This review stays on Level 4, before owner approval of Level 5.

The model checked coverage only at the activation origin or swapped partner. A rocket launched on a clean cell could cross a covered cell without acquiring coverage. Presentation also held the pre-activation floor snapshot until the next playback phase, hiding coverage while the projectile was moving.

The corrected rule evaluates contact times along each outgoing rocket ray. After contacting covered floor, that ray paints the remaining active cells ahead of it. It does not retroactively paint the traveled segment or seed the opposite half. Chained activations use coverage that has already arrived; future coverage cannot seed an earlier projectile. Seeker launch contacts and landing payloads, and orb-converted powers, have separate propagation channels. Aerial paths do not paint unrelated cells beneath them. Bomb payloads inherit coverage at their own detonation center; edge-only bomb pickup is not established by the retained reference footage and is not claimed as verified parity.

Floor events survive playback merging and local continuation. The connected surface and objective counter advance together at the contact times. Deep-purple artwork, board shape, 30 moves, initial tiles, seed 759, objectives, four-color palette and ordinary power/damage recipes retain their settings.

Runtime/data changes:

- `M46/Runtime/CoveredFloorPropagation409.cs`: per-ray/per-payload timing and causal chained propagation.
- `M46/Runtime/BoardModel.cs`: versioned opt-in, timed coverage events and phase snapshots.
- `M46/Runtime/ReviewPlan.cs`: expose each blast's existing radius to the propagation evaluator; damage is unchanged.
- `M46/Runtime/BoardPlayback.cs`, `LocalCascadePlayback.cs`, `LocalCascadeContinuation.cs`: preserve and retime coverage events with their effects.
- `M46/Runtime/BoardPresentation.cs` and `M47/Runtime/GameplayScreen.cs`: synchronize visible coverage and the goal counter.
- `M47/Data/Levels/C01_L004.json`: `floorTransportVersion: 1`. Other current levels retain version 0.
- `App/Profile/Runtime/VersionedLevel117.cs` and `Resources/HOTR_LegacyLevels409/C01_L004.json`: retain the exact predecessor for saved attempts. Its SHA-256 is `6C6E177B069B218ED37CE56B49D146C8FDB2632853B8626653F1228D9DF8D3BD`; older saved attempts retain their original rules.

Verification:

- Native Unity 2022 passes 2,204 focused checks: four travel directions, independent rocket halves, clipped geometry, swaps, chains, seekers, converted rockets/bombs, delayed coverage, Soil isolation, checkpoints, playback counters and a default-seed clear.
- The existing saved-level regression passes 765 checks across all 50 definition bindings. This is an editor model/profile test, not fifty Android playthroughs.
- Twenty bounded ordinary-action Level 4 paths produce 17 wins, three out-of-moves outcomes and zero model faults; all winning paths replay exactly. This is not human difficulty certification.
- Final Android build B passes on physical realme and LDPlayer. A real OS tap starts a clean-origin rocket, with the seed at (4,4). Its first power phase covers (4,4) through (8,4), without backward paint. Both devices capture intermediate coverage of two cells, with zero floor/HUD mismatch frames.
- A separate real OS reference swipe gives 29 moves / 73 uncovered cells and the expected footprint. After an explicit reset, the checked 17-handler-action route covers all 77 cells with 13 moves remaining on both devices. This uses normal playback speed; it is not seventeen OS gestures or a human balance test. Phone samples 4,375 frames; LDPlayer samples 4,519. Both report zero managed runtime errors/exceptions, forbidden tiles or out-of-mask floor observations.
- Build A exposed an overlapping gem/power in the test-only demo fixture. It was corrected and added to native regression coverage before final build B. Failure reports are retained separately; only build B is accepted.

Final separate test APK: `E:\HOTR_BuildTemp\Review409\GoldenHeart_GameplayReview409B.apk`, package `com.heartoftherain.review409`, version `0.9.170-review409` / code 3. SHA-256: `26a3c739f7320b29bead25642368bb4606fff45a5f77ab37835c2f3685188a96`. Build errors/warnings: zero. Source/build inputs are recorded in the evidence. The corrected manual test stays installed on the phone; completed/superseded probes are removed. The main app remains `0.9.170` / code 337 with its profile untouched.

The retained Match Villains comparison still exposes separate refill/cascade and power-birth differences: the first two settled boards differ by two and six colors, the sixth recorded action leaves 41 uncovered cells instead of 40, and the seventh recorded bomb tap is rejected because that bomb is absent. A mandatory first-gesture tutorial also remains open; the production floor introduction and its visibility timing pass. These discrepancies are not closed by the transport fix. There is no justified hidden-RNG or power-recipe replacement in this patch.

This is a source implementation and isolated Android verification. No main release, hosted catalog or VPS replay worker was published. The new definition and matching worker require qualification together before production catalog rollout. The separate FirstStart retired-tile error recorded in Review408 remains open.

[Comparison and captures](../../Verification/Evidence/GoldenHeart/Review409/Comparison.html), [native checks](../../Verification/Evidence/GoldenHeart/Review409/NativeChecks.json), [reference audit](../../Verification/Evidence/GoldenHeart/Review409/ReferenceAudit.json), [phone](../../Verification/Evidence/GoldenHeart/Review409/Phone/DeviceChecks.json), [LDPlayer](../../Verification/Evidence/GoldenHeart/Review409/LDPlayer/DeviceChecks.json).
