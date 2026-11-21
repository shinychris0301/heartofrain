# Level 45 — upper-right board correction

Level 45 — upper-right board correction

The two extra upper-right cells were real level-data additions from the earlier nine-column adaptation. They were not a clipping or rendering artifact. Removed (8,9) and (8,10), their two ordinary tiles, two covered-floor entries and the extra column spawn point. The board bounds are now 8 columns × 11 rows with 83 active cells, matching the native Level 45 mask. The five left-side cutouts remain unchanged. Other levels retain their existing layouts.

The narrower board initially auto-enlarged its cells by 12.5% because camera fitting divided the available width by 8 instead of 9. Gameplay fitting now keeps the original nine-column visual scale without changing the eight-column active geometry. Actual device cell pitch is 75.111 pixels, matching the original 75.111 pixels. Tiles, obstacles and effects retain their previous size; the eight-column board is centered with more side space. Touch and objective-flight coordinates use the same camera.

The two native bottom-left seeds still start empty. Floor coverage starts at two cells instead of four, so all 81 floor targets remain valid. The 20 moves, seed 361045, 63 one-hit eggs, both three-hit seals, all 14 native corridor colors and the existing power/floor mechanics are unchanged. The generated board surface, mask, connected floor mesh, ray length and touch bounds follow the corrected dimensions; this is a data and geometry correction rather than hiding tiles. The first APK exposed a production renderer guard that only accepted nine columns. ActiveBoardVisual281 now permits the exact 83-cell Level 45 definition while retaining its previous restrictions for other boards. The final native check constructs both production surfaces and reads back every active/cutout mask cell on the GPU. The failed first APK/report is retained separately; all final device results refer to Build C.

Saved attempts retain their exact previous definitions and checkpoints. Both earlier 85-cell revisions still recover their own generated surface and mask instead of using the current board. The older pre-integration definition also resolves. Approved art, materials and GUIDs are preserved. Level 44 is unchanged.

Tests: 7078 native Unity 2022 checks and three GPU stages, with zero engine errors. All 32 regression suites pass. Android build reports zero errors and warnings. The physical realme passed 4747 audited frames: an actual OS tap in the visible right margin outside the corrected board changed nothing; the first ordinary swipe matched the checked model. Normal-speed GameplayScreen handlers then cleared all objectives in 16 moves with 4 left, using no owned tools or Continue. Four power absorptions, egg fall, shell scatter, seal retirement, floor spreading and retry passed. Zero audited runtime, HUD, bounds, terrain-mesh, material or text faults. The installed APK hash is verified and the phone is left at a fresh manual Level 45 opening. The superseded Review 457 test package is archived and uninstalled; main app 337 / 0.9.170 and saved progress remain intact.

The two-cell geometry discrepancy is closed. Exact later refill/RNG, cascade targeting, sound and human difficulty remain unproven; the native reference includes five event powers that are excluded from our clean opening. This remains a separate preview and does not claim main-app or backend integration. Level 45 awaits owner review; Level 46 has not started.

APK: E:\HOTR_BuildTemp\Review458\GoldenHeart_GameplayReview458C.apk
SHA256: ab4072ba4409fc9880d20199739f010d516b6d503600e793c9cad6ccc48faabc

Changed source: `M47/Data/Levels/C01_L045.json`, `App/Profile/Runtime/VersionedLevel117.cs`, `Verification/Editor/VersionedLevel117Verification.cs`, `M46/Runtime/BoardModel.cs`, `M47/Runtime/GameplayScreen.cs`, `M47/Runtime/ActiveBoardVisual281.cs`, `M48/Runtime/ReviewLayoutPure.cs`; exact prior resource/metas, `LevelFortyFive458Verification.cs`/meta and `Verification/Tools/Review458`. No original art or GUID replacement.

[Visual comparison](../../Verification/Evidence/GoldenHeart/Review458/Comparison.html). Evidence also includes `ReferenceMaskMatch.json`, `GeometryDiff.json`, `DefinitionDiff.json`, `SourceCloneParity.json`, native/regression/build and physical-device receipts.
