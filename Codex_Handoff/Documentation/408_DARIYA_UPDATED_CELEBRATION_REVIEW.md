# Dariya — green dress celebration update

16 November 2026. Inspected `HeartOfTheRain_VillageWell_Home.unitypackage` as supplied assets/reference material. The owner's request concerns the recreated level-completion character, not the separate Home redesign contained in the same package. Package Editor builders and replacement runtime controllers were not executed/imported.

Updated the existing M68 runtime asset contents while preserving every existing `.meta`, GUID, importer setting and resource binding:

- `M68Celebration/Art/Dariya_Master.png`: brown curly hair, green embroidered dress, olive cloak and hair flowers.
- `M68Celebration/Mesh/Dariya_Blink_Texture.png`: matched closed-eye texture.
- `M68Celebration/Mesh/Dariya_Positions.f32.bytes`, `Dariya_Indices.i32.bytes` and `Dariya_Mesh_Clip.json`: matched new deformation/topology, 210 frames at 60 samples/second, 5,070 vertices and 6,698 triangles.
- `M68Celebration/Art/Dariya_Reduced_Motion.png`: matching static portrait.
- The two existing M68 handoff documents now describe the supplied revision. UVs, particles, halo and audio already match the package and were retained.

No production runtime C# or Home artwork was changed for this integration. The existing `DariaCelebrationView`, `VictoryCelebrationPlayer` and chapter player already support this mesh format; reward settlement, covered Home handoff, chapter progression, accessibility and SFX settings keep their existing wiring.

Verification:

- Native Unity 2022 validates all motion/index/blink data and renders the six requested pose times, peak blink and reduced-motion portrait through the actual M68 renderer.
- Native Home lifecycle checks pass natural startup, opaque-scrim handoff, pause/resume, skip fade, once-only completion, reduced motion and chapter-finale callbacks. The verifier now uses a direct Home fixture and writes to the explicit E: evidence output.
- Physical realme and LDPlayer each pass five actual-player cases over a paused live-board fixture: natural, reduced/muted, skip, pause/resume and cancel. Zero managed runtime errors/exceptions. Captures confirm the green costume, both hand gestures and blink. These are presentation tests, not a natural win or reward transaction test.
- Capture-heavy runs include PNG encoding stalls. The uncaptured warm phone pause/resume case averages about 60 fps; this is not a cold-start performance certification.
- Isolated Android preview builds with zero errors/warnings. Clone guards/settings restored; completed phone/emulator test packages removed per the standing cleanup preference. The main app and the Level 4 manual preview remain separate.

Preview APK: `E:\HOTR_BuildTemp\Review408\GoldenHeart_DariyaReview408A.apk`, package `com.heartoftherain.review408`. SHA-256 `44e5208208d361c2bc6c56f74d0ce754167ccd0c40ccedd07cfd5e67cbbf48fc`.

Separate finding: the old FirstStart-based celebration test exposed a real practice-board lookup failure for retired `tile0`. Its three lesson JSONs still contain the six-color palette. This was not caused by the Dariya data change and remains open; do not claim fresh-install acceptance. See `Verification/Evidence/GoldenHeart/Review408/FirstStartFixtureFailure.json`. A guided-practice palette correction needs its own rule/render validation.

[Comparison and physical captures](../../Verification/Evidence/GoldenHeart/Review408/Comparison.html), [import receipt](../../Verification/Evidence/GoldenHeart/Review408/ImportReceipt.json), [phone checks](../../Verification/Evidence/GoldenHeart/Review408/Phone/DeviceChecks.json).

The owner subsequently requested Level 4 power-up/floor propagation corrections. That investigation continues separately; Level 5 is not approved.
