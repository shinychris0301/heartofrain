# Winter loading screen portraits

The startup illustration now uses the supplied portrait sheets for Daria on the left, Peter in the center and Fevronia on the right. The revised painting gives the characters clearer eyes and expressions, distinct curls and facial hair, and finer detail in Fevronia’s braid and circlet. The scene still places the map, lantern and golden crystal between the snow-covered well and the decorated spruce. [Current artwork](../../../Unity/Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Loading.png)

The original PNG decoded to the same RGB24 pixels as the texture bound to the startup scene in signed build 423. The loss of detail was visible in the original illustration itself. The replacement uses the same 941 × 1672 canvas and Unity asset GUID. The launch scene places the localized status, logo and progress bar over the illustration at runtime. [Build 423 pixel audit](../Release423/PackageAudit.json)

## Unity comparison

| Before | Revised |
|---|---|
| [![Original loading screen](Native/Before/Launch_ru_393x852.png)](Native/Before/Launch_ru_1080x2400.png) | [![Revised loading screen](Native/After/Launch_ru_393x852.png)](Native/After/Launch_ru_1080x2400.png) |

Select either phone image to open its 1080 × 2400 capture. [Original tablet view](Native/Before/Launch_en_768x1024.png) · [Revised tablet view](Native/After/Launch_en_768x1024.png)

Unity 2022.3.62f3 Play Mode rendered both versions at five portrait sizes and passed all four startup routes. All three faces fit the tall phone crop and remain clear of the logo and loading status. Ten focused checks passed for the scene binding, logo layout and uncompressed Android RGB24 import. The captures use simulated safe areas and a fixed progress sample. [Frame hashes and route results](Native/Verification.json) · [Artwork checks](Native/Artwork.json)

The separate narrative review stopped on an existing Chapter 4 test that expects the English title when Spanish is selected. The game supplies a Spanish title. [Test result](Native/Narrative.json) · [Title translations](../../../Unity/Assets/HeartOfTheRain/App/Localization/Runtime/StoryLocale.cs)
