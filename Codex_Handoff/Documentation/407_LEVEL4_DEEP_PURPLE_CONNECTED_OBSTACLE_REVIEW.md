# Level 4 — deep-purple connected floor obstacle

16 November 2026. Owner requested a new design/color and no gaps between neighboring Level 4 obstacles, then clarified that deep purple applies to the obstacle itself.

The active Level 4 mechanic is a spreading floor under regular tiles, starting at (4,4). It has no crate or other obstacle bodies. The previous 64×64 Rain Seal sprite was opaque only across pixels 3–60 at its horizontal center. Its transparent margins and repeated gold frames made every cell look separate. The old per-cell alpha fade also temporarily exposed the underlying checkerboard when coverage expanded.

The floor now renders as a single mesh of joined cell faces. Shared edges use the complete cell width, while exposed edges receive a restrained bevel and rounded outer corners. Face colors are deep purple `#6F3291` → `#4F1D6F`, with a `#B77FD1` lit edge and `#301244` depth edge. The objective and introduction icons use the same style. New coverage is opaque immediately, with a 0.22-second fading sheen. This color change applies to the floor obstacle; scenery, checkerboard, tiles, header/footer and other obstacle art keep their settings.

Changed runtime files:

- `Unity/Assets/HeartOfTheRain/M47/Runtime/ConnectedFloorSurface407.cs`: topology, contour attributes, growth sheen, matching icon and owned-resource disposal.
- `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review407/Resources/HOTR_Floor407/ConnectedFloor407.shader`: continuous face shading, external bevel and antialiased contour.
- `Unity/Assets/HeartOfTheRain/M47/Runtime/CoveredFloorVisual255.cs`: matching objective icon for floor goals; existing surface/mask and Soil artwork retained.
- `Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs`: create/update/dispose the connected floor renderer. Board data, M46 rules, moves, goals, seeds, checkpoints and tile sizing were not edited for this change.

Verification:

- Native Unity 2022 GPU readback passes 27,605 assertions, including 26,068 shared-edge/junction pixel samples. Seven shapes cover isolated, horizontal, vertical, four-cell, concave, hole and full 77-cell layouts. Growth stays opaque and inactive corners stay transparent.
- The 240 existing Level 4 native model/checkpoint checks pass. Actual GameplayScreen rendering verifies the opening, first spread, sheen retirement, matching goal icon and archived moss reload. Soil retains its separate artwork.
- Final deep-purple Android build passes with zero build warnings/errors. Both physical realme and LDPlayer pass the real first OS swipe (29 moves / 73 unpainted), then an explicit board reset and a separate normal-speed 17-handler-action full clear. All per-action counters agree; 77 cells covered and 13 moves remain. Phone sampling covers 5,420 frames; LDPlayer covers 5,919; zero managed runtime errors/exceptions on both.
- Physical screenshot sampling confirms the deep-purple goal face (RGB 94/39/127 at the retained center sample). The test APK has version code 2; rendering source/shader hashes match the built clone. Production build guards/settings were restored.

Final test APK: `E:\HOTR_BuildTemp\Review407\GoldenHeart_GameplayReview407B.apk`, isolated package `com.heartoftherain.review407`, version `0.9.170-review407` / code 2. SHA-256: `8e79897187161c68a9805365ca947802988b7759aa45820849f6764ee6bf1235`.

The new test app remains installed on the realme in manual mode with a Level 4 restart control. The superseded blue-floor `review406` phone app and completed emulator `review407` app were removed. Main package `com.heartoftherain.game` remains `0.9.170` / code 337; its profile and the hosted catalog were not updated by this preview.

[Before/after comparison](../../Verification/Evidence/GoldenHeart/Review407/Comparison.html), [physical test](../../Verification/Evidence/GoldenHeart/Review407/Phone/DeviceChecks.json), [cross-platform counters](../../Verification/Evidence/GoldenHeart/Review407/PlatformComparison.json), [native GPU checks](../../Verification/Evidence/GoldenHeart/Review407/NativeGPUChecks.json), [source/build input hashes](../../Verification/Evidence/GoldenHeart/Review407/PresentationInputs.json).

Full reference refill/power parity, the seventh recorded tap and mandatory first-gesture tutorial remain open from Review406. This closes the connected appearance gap; the deep-purple design awaits owner review. Level 5 has not started.
