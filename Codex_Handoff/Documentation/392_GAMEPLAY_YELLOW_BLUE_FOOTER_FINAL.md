# Gameplay footer palette correction (review 392)

The gameplay footer no longer creates the large `Panel_Dock` image. The four booster panels and Settings retain their geometry and hit targets. The owner clarified that booster faces must remain yellow, and only the dark frame and quantity badge should change to blue. `GameplayBlueControls390.shader` now maps every opaque border and badge pixel to one flat blue, approximately `#0878C4`, while keeping the yellow face and the brighter selected face. The Settings control remains blue with a light gear. The previous all-blue and mixed-border previews are superseded; see `Verification/Evidence/GoldenHeart/Review392/Comparison.html`.

## Source

- `Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.cs` removes the footer tray at runtime and assigns separate materials to the existing booster face, selected face, backing outline, count badge and Settings button. These materials are destroyed with the HUD.
- `Unity/Assets/HeartOfTheRain/M47/Art/GameplayBlueControls390.shader` and `.meta` keep the existing sprite silhouettes and alpha but provide the corrected yellow/blue colors.
- `Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayUIAssets.cs`, `M47/GameplayUIAssets.asset`, and active full-game `M48/M48GameplayUIAssets.asset` bind the shader. The original sprite assets and GUIDs are retained.

## Verification

The signed visual preview APK is `E:\HOTR_BuildTemp\Review392\GoldenHeart_0.9.170_337_YellowBlueFooterFinal.apk`, SHA-256 `43CF0A2A9DC7E2C77BCC2BFB53F1061E293171BE2D6D910440F4F430B42AEB72`, 243,497,054 bytes. Unity's `Native.json` reports `PASS_DIRECT_LIVE293`, version `0.9.170`/code `337`, and zero build errors and warnings. The existing release certificate signed the build. The package is a visual preview and does not have a new version code for RuStore submission.

LDPlayer at 900 × 1600 displayed a Level 9 gameplay board with no footer tray, four yellow booster faces, one blue border color, blue quantity badges, and the blue Settings control. Tapping Settings opened the modal. Filtered Unity/shader/fatal logs had zero errors. The corrected APK installed in place on the realme, which reopened at Home with Level 18, the 85.9K wallet display, and four lives visible before and after; filtered logs had zero errors. A physical gameplay-footer capture was not taken, to avoid starting another level and spending a life. Live ads, payments and gameplay balance were outside this scoped visual check.
