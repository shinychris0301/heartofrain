# Option F font rollout — Daily Gift

4 November 2026. This stage applies the approved Rubik and Onest font roles to the existing Daily Gift design. It keeps the R1 art, card geometry, reward schedule, service calls and claim logic intact.

## Changes

- The title uses the Rubik 800 TextMeshPro asset with bounded auto sizing and no wrapping or rich text. The claim action and reward quantities use Rubik 700; supporting labels use Onest 700; the introduction, status, preview and descriptive copy use Onest 500.
- The Play Mode review now waits for the page's existing asynchronous first art load before exercising claim/layout checks. Its capture helper creates its output directory before writing images. These changes are confined to the test fixture.
- The isolated Unity 6 font preparation script syncs the changed Daily Gift renderer. The Unity 2022 source project's engine version was not changed.

## Verification

- Unity 2022 font role/atlas/glyph checks passed. Daily Gift Play Mode passed **2,878 checks across 30 layouts**: five locales at 393×852, 320×568, 430×932, 768×1024, 844×390 and 320×480. The suite uses an isolated in-memory profile and checks claim idempotency and UI states; it makes no live reward claim or provider request. The initial run exposed the outdated same-frame art-load assumption, which was corrected before the passing run.
- Signed sandbox Android v192 built with zero errors and three unchanged Yandex dummy-ad warnings. Package `com.heartoftherain.game`, version code 192, signing certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`, and APK SHA-256 `8d54dd6308db7b18b604b122edbbf6f1d9cb954b5ccdafe5c84a3e291eb220d8` were verified before installation.
- v192 installed over v191 on the connected realme. Native 720×1600 Russian before/after captures show the title, seven reward cards and claim button contained in the original panel. The Home screen still displayed Level 15, 250.9K coins and 5/5 lives after upgrade. The checked AndroidRuntime/Unity error log had no matching exception. See `Verification/Evidence/FontOptionF/Comparison.html` and the accompanying Editor/build JSON reports.

## Remaining acceptance

No live gift was claimed during the phone inspection. Independent small-phone and tablet Android captures remain open; Editor size checks are not a substitute. Other pages still need their own staged font review. This is a signed sandbox test APK, not a store publication decision.
