# Golden Heart narrative and loading logo review

The working app name is **Golden Heart: Legend of Murom**. The Android package ID,
version, signing configuration, and the isolated gameplay candidates were not
changed by this art and story pass.

## Supplied material and bindings

- The original `E:\golden heart\loading.png` was replaced for the loading page by
  `E:\golden heart\photo_2026-11-14_07-28-03.jpg`. The replacement retains the
  supplied characters and central artwork at their source scale, with generated
  sky above and meadow/foreground below to fit the existing 942×1670 portrait
  canvas. The final image is `Launch/Art/GoldenHeart_Loading.png`; its Unity GUID
  and launch-page binding are unchanged.
- `chapter 1.png` and `chapter-2-Royal Courtyard and the Golden Heart.png` are
  copied to `Chapter01_GoldenHeart.png` and `Chapter02_GoldenHeart.png`. The Home,
  Journey, First Start, and Chapter 1 celebration asset bindings use them. The
  differently sized portrait sources are displayed with a centered cover crop;
  their aspect ratios are not distorted.
- PDF English stories 001–100 replace the previous Journey story text. The
  mapping is PDF chapter 001 to game Chapter 1, PDF chapter 002 to game Chapter 2,
  and so on. The corrected Chapter 79 text is taken from the supplied PDF.
  Gameplay still has authored levels only through Level 50. Unprovided later
  chapter illustrations remain unrevealed.
- The Russian launch wordmark reads **ЗОЛОТОЕ СЕРДЦЕ / ЛЕГЕНДА МУРОМА**. It uses
  large two-line faceted gold lettering, cobalt/navy depth, highlights, and the
  central blue crystal to match the earlier `Title_Logo_RU_R1.png` treatment.
  The English counterpart uses the same construction. Both source masters are
  transparent 1774×887 PNGs under `Verification/Source/GoldenHeart`; the Unity
  textures are edge-prepared 1280×640 PNGs with stable Unity GUIDs. Russian is the default app language,
  and changing language switches the launch logo immediately. The final raster
  versions were made with the built-in image generation tool, using the earlier
  logo as the style reference and the exact localized words as the text input;
  the generated PNGs were copied into the Unity workspace.

## Verification

- Unity 2022.3.62f3 asset/scene/story review: `Verification/Evidence/GoldenHeart/NativeReview.json`, **PASS**, 1,804 checks.
- Unity Editor Play Mode launch review after the revised logo:
  `Verification/Evidence/GoldenHeart/LaunchReview/Native_Review.json`,
  **PASS_NATIVE_LAUNCH_INTEGRATION**, 1,441 checks. It captures both logo
  languages at 393×852 and 320×480, checks localization, simulated safe-area
  geometry, scene handoff, and release of transient loading textures. See
  `Launch_ru_393x852.png` and `Launch_ru_320x480.png` in that folder.
- Journey font/wrapping review:
  `Verification/Evidence/GoldenHeart/JourneyFontReview.json`,
  **PASS_JOURNEY_FONT_STAGE**, 3,777 checks.

The Unity captures above are Editor checks, not a full-app Android result or a
RuStore release APK. The supplied PDF has English and Korean manuscript text;
the active app has no Korean locale. Chapters 1 and 2 have approved translations
for the supported locales; later chapters currently show the new English source
text until translated. The RuStore store listing name is managed separately.

## Logo edge correction and device check

The generated 1774×887 masters contained a broad low-alpha glow around letter
edges. With mipmaps off, Unity had to shrink those textures substantially on a
portrait screen, making the glow appear like blurred lettering. The reproducible
`Verification/Tools/GoldenHeart/prepare_logo.py` now downsamples each master
once with Lanczos, sharpens the color and alpha, and keeps only a narrow
antialiased edge around solid painted forms. The 1280×640 prepared PNGs retain
the same Unity asset GUIDs and uncompressed, bilinear UI import settings.

A separate internal Android fixture used the exact prepared Russian texture,
loading art, `LaunchLayout.Build`, and UGUI `RawImage` placement. Unity
2022.3.62f3 built it with **0 errors, 1 warning**. The realme at 720×1600
captured `Verification/Evidence/GoldenHeart/DeviceEdge/Realme_720x1600.png`;
the gold and navy boundaries appeared crisp. The fixture package
`com.goldenheart.logopreview` and its temporary device screenshot were removed
after capture. This check validates the visual texture and placement on Android,
but is not a full-game Android build or a RuStore release. A direct build of
the main project through `NativeAndroidBuild.Run` was blocked by the existing
Ads107 controlled-build policy (`Ads107SdkRequired`,
`Ads107OwnedProfileRequired`, `Ads107NoScriptDebugging`,
`Ads107PackageMismatch`); see
`Verification/Evidence/GoldenHeart/DeviceEdge/MainAppPreviewBuildGuard.json`.
The policy was not bypassed. The generated Android fixture cache under
`E:\HOTR_BuildTemp\GoldenHeartLogoPreview\Library` is regenerable, but automatic
approval review rejected its deletion with “blocked by policy”; the tested APK
and Android screenshot are outside that Library folder.

## Final logo generation inputs

The built-in image generation tool was used in transparent edit mode, with
`Launch/Art/Title_Logo_RU_R1.png` as the Russian style/edit target. The English
pass used the finished Russian mark as its style/edit target. Exact text and
critical style prompt for the Russian pass: **“ЗОЛОТОЕ / СЕРДЦЕ / ЛЕГЕНДА МУРОМА;
preserve the original high-end fantasy-game logo style: sculpted luminous
faceted golden serif capitals, thick royal-blue/navy three-dimensional
extrusion, copper-gold beveled edges, crisp ivory highlights, jewel sparkles,
and the centered blue diamond with gold horizontal flourishes; transparent
background; no plaque, scenery, or additional text.”** The English pass used
**“GOLDEN / HEART / LEGEND OF MUROM”** and the same style constraints. Both
outputs were visually checked for spelling and Unity capture before integration.

## Replacement loading background, 14 November 2026

The supplied JPG is 921×1280 and would crop the side characters if stretched to
fill the existing 942×1670 loading image. `Verification/Tools/GoldenHeart/prepare_loading_background.py`
creates a transparent-band edit input, then composites the original central
image over the completed extension. Its pixel assertion verifies that the
central region remains unchanged after the extension. The source JPG, previous
loading PNG, and completed extension base are retained under
`Verification/Source/GoldenHeart` for reproducibility. The extension used the
built-in image generation tool in edit mode with this instruction: fill only the
transparent upper band with matching blue sky and clouds and the lower band
with matching meadow and well foreground; preserve the three characters and
central artwork; add no lettering or logo.

Unity Editor Play Mode captures at 393×852 and 320×480 passed the native launch
review above. A separate Android preview fixture using the exact final image,
Russian logo, and launch layout was built with 0 errors and 1 warning and
captured on the realme at 720×1600 as
`Verification/Evidence/GoldenHeart/NewBackground/Realme_720x1600.png`.
The preview package was uninstalled after capture. This is a scoped loading
screen device check; the full game was not rebuilt for this background change.
