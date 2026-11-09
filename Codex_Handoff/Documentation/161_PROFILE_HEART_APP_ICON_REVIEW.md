# Review 161 — Profile Heart app icon

3 November 2026. The owner supplied `Golden Heart Jewel on Storybook Stone.png`, `Heart_of_the_Rain_App_Icon_Assets_R2.zip`, and `Profile_Heart_App_Icon.unitypackage` for the Android app icon.

## Package and implementation

The ZIP passed CRC validation. Its 512×512 store and Unity PNGs, the Unity package asset, and the manifest all identify the same SHA-256: `af0bcd9fcb02bb7e9345d65f631d708490ffbe210d9beb26519377d51375962f`. The attached 1254×1254 master matches the ZIP's master SHA-256 `78b044618f717ded895e5e1995c8db7c6204f685a162dba89c57e64e4d11869e`. The package's README gives import suggestions; it does not alter the project's existing Android icon bindings.

The ZIP contains a complete square icon and legacy sizes, but **no adaptive foreground/background layers**. To avoid putting the complete square artwork inside Android's adaptive foreground mask, I used the built-in imagegen editing tool to derive a transparent golden-heart foreground and an opaque sapphire/storybook-stone background from the supplied master. The foreground's alpha-above-24 bounds are x=228–1022 and y=260–1020 on a 1254×1254 canvas; it fits within the central adaptive mask area. The background is fully opaque. These are derived art, not assets supplied by the package.

The following existing Unity assets were replaced in place, retaining their `.meta` GUIDs and Player Settings bindings:

- `Unity/Assets/HeartOfTheRain/App/Launch/Art/App_Icon_R1.png`: the package's exact 512 px square icon (`af0bcd9f...`).
- `Unity/Assets/HeartOfTheRain/App/Launch/Art/App_Icon_Adaptive_Foreground_R6.png`: derived transparent foreground (`0b5ad3fc...`).
- `Unity/Assets/HeartOfTheRain/App/Launch/Art/App_Icon_Adaptive_Background_R6.png`: derived opaque background (`66782ff5...`).

The historical filenames remain for GUID and native resource stability. The master and store square are staged at `Release/RuStore/Art/Profile_Heart_Master_1254_R2.png` and `Profile_Heart_Store_512_R2.png`; no RuStore listing was changed. The package's native density PNGs are alternatives to the project's generated resources and were not imported as duplicate Android definitions.

### Derived-image prompts

Built-in imagegen edit, transparent foreground, referenced package master:

> Use case: background-extraction. Asset type: Android adaptive launcher foreground layer for Heart of the Rain. Input image: the supplied Golden Heart Jewel on Storybook Stone master. Extract the SAME faceted golden heart with central golden droplet, retaining its geometry, gold facets, highlights, and polished storybook style. Remove the blue backdrop, flowers, stone floor, lighting halo, and all scenery. Output a square PNG with true transparent alpha; center the jewel so its visible bounds occupy about 58% of the square width and height, with generous transparent margins for Android circular and rounded-square masks. No text, no added ornaments, no new outline, no shadow outside the jewel.

Built-in imagegen edit, opaque background, referenced package master:

> Use case: precise-object-edit. Asset type: opaque Android adaptive launcher background layer for Heart of the Rain. Input image: the supplied Golden Heart Jewel on Storybook Stone icon master. Remove ONLY the large gold heart jewel in the center and reconstruct the scene naturally behind it: deep sapphire-blue softly blurred village light above and warm old storybook stone paving at the bottom, preserving the original small red flowers near the lower sides. Keep the input's palette, lighting, perspective, and painterly finish. The center must contain no gold heart, droplet, silhouette, watermark, logo, text, or added object. Square composition, full-bleed, completely opaque background for a separate adaptive icon foreground.

## Verification

- Unity 6000.3.27f1 `Startup99Verification`: **41 checks passed**. It verified exact file hashes, PNG dimensions, transparent safe-zone foreground, opaque background, stable GUIDs, Unity icon slots, generated native XML and copied resources. [Editor receipt](../../Verification/Evidence/Review161/StartupTest/Startup99.json).
- Signed Android direct-sandbox **0.9.173**, version code 173: **zero errors and zero warnings**. [Build receipt](../../Verification/Evidence/Review161/Android_Build.json) records APK SHA-256 `d3571a213eb1beb3e0c90e4e16394c93b0ff9a24c24899f59d9685e1010cf0b5`. Generated native resources match the three new PNG hashes exactly. The APK is `C:\HOTR_Direct140\DirectSandbox04\Game\Builds\Review173\HeartOfTheRain_DirectSandbox173.apk`.
- Installed v173 over v172 on the connected realme. Android App details shows the new heart icon without obvious clipping in its rounded-square mask. Opening the app retained Level 13, 3,250 coins and 4/5 lives. See the [device comparison](../../Verification/Evidence/Review161/Comparison.html).

A physical circular-mask launcher and the RuStore listing image remain to be checked separately. This icon-only review did not test purchases, ads or social services.
