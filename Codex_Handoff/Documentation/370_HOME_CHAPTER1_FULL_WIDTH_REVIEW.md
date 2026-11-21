# Chapter 1 Home background framing

14 November 2026. The Chapter 1 painting is 1122×1402 (aspect 0.800).
Home previously used a centered cover crop. At 720×1600 (aspect 0.450), that
showed only about 56% of the painting's width, cutting off the two sides.
The source painting itself was correct.

## Change

- HomeChapter01_Portrait.png is a Home-only 1122×2493 version. Its upper sky
  and lower meadow extend the original scene; the central 1122×1402 painting is
  composited back with exact pixels except for 80-pixel seam blends. The source
  Chapter01_GoldenHeart.png remains unchanged (SHA-256
  4383ACBB25486951742B9B6CA8FE688EF15004C9E49008FE88B252E244A8E2CC)
  and stays bound to Journey and First Start.
- HomePageAssets.asset binds only the Home Chapter 1 field to the new sprite
  (GUID f7df6d697f5244d9b93353f59a1484d2). The Home binding refresh path
  uses the same asset. Chapter 2, backgrounds selected by saved chapter
  progress, navigation and interactive geometry are unchanged.
- The new Android texture uses the existing Home ASTC 4×4 import policy at full
  resolution. The final PNG is 5,259,212 bytes, SHA-256
  178CD137230CB1D4C391CE70CA0E08F569229E403DB1DB7A2B339E1DCD04989C.

## Verification

The reproducible edit input/compositing script is
Verification/Tools/GoldenHeart/prepare_home_background.py; its finish step
asserts that the central source pixels are preserved. The image extension was
made with the built-in image generation tool in edit mode. Prompt: fill only
the transparent upper and lower bands with matching bright daylight sky,
foliage, stone well foreground and daisies; preserve the original characters,
architecture and central composition; no text, logo or new focal object.
The generated extension base is retained in
Verification/Source/GoldenHeart/HomeChapter01_Outpaint_Base.png.

Unity 2022.3.62f3 Play Mode used the actual HomePage and bound assets in an
isolated preview state. Verification/Evidence/GoldenHeart/HomePortrait/Report.json
is PASS_NATIVE_HOME_PORTRAIT with no logged errors. Its three captures are
Home_720x1600.png, Home_393x852.png, and Home_320x720.png. Horizontal
UV coverage is 99.99%, 100%, and 98.75%, respectively. All three captures were
visually inspected: the cottage, characters, well, event icons, level button
and navigation remain visible and aligned. The native asset/scene/story review
passed 1,805 checks, including the new Home binding and Android ASTC setting.

The separate internal Android visual APK at
E:/HOTR_BuildTemp/GoldenHeartLogoPreview/Builds/GoldenHeart_HomeVisualPreview.apk
was built with Unity 2022.3.62f3 (0 errors, 1 warning), signature-checked and
installed as com.goldenheart.homepreview on the realme. It displays the exact
720×1600 native HomePage capture. The inspected physical screenshot is
Verification/Evidence/GoldenHeart/HomePortrait/Realme_720x1600.png; the build
hash and package checks are in AndroidPreviewReceipt.json. The production game
package and its saved progress remain intact. This APK is a static visual
fixture: buttons, services and gameplay are not live. It remains installed
for the owner's visual review, then should be uninstalled under the existing
test-APK cleanup preference.

The main Android app was not rebuilt or installed for this change. Its live
Home rendering and performance still need a later controlled full-app build.

Subsequent review371: the full signed game was rebuilt as code 329 and installed
on LDPlayer and the realme. Both show the full-width Home painting; the realme
retained Level 17 progress and wallet state. See
371_FULL_GAME_ANDROID_STARTUP_AND_RELEASE_CANDIDATE.md.
