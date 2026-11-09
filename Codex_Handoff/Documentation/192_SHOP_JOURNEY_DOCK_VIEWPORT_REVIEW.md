# Shop and Journey content above the main tab bar (review 192)

The visible blue strip and clipped controls came from page geometry, not a green or blue defect in the painted background. Journey and Shop rendered the full-screen backdrop and fixed dock in a root created **before** the scroll viewport. The scroll viewport was therefore drawn in front of the dock. Journey also reserved only the ordinary dock height although the selected tab plate rises above it. Shop placed its preview/status note in the fixed chrome at the bottom of the offers viewport, where it crossed offer cards.

The current layout keeps the main tab bar on the Journey archive, Journey reader and Shop. Each page now has a dedicated backdrop root behind the viewport, followed by the scroll viewport and a foreground header/dock root. The viewport ends at the actual top of the bar artwork. The selected tab stays in front of scrolling content, while the scroll range and compact padding let story actions and the last Shop offer move fully above it. Shop's preview/status note is part of scrollable content rather than a fixed overlay. The story action row was raised slightly to clear the selected plate when it is already visible on a larger portrait screen.

`MainNavigationLayout.BarTop` and `SelectedPlateTop` derive those boundaries from the existing approved dock dimensions. The dock sprites, positions, navigation routes, story text, offers, prices and purchase logic are unchanged. Review 191's intermediate hidden-dock experiment is superseded.

Verification:

- Unity 2022 `JourneyReview.Validate` and `ShopReview.Validate` passed at 360×640, 900×1600 and 960×540. Logs: `.verification-cache/FontOptionF/JourneyDock192_FinalAction.log` and `ShopDock192_Acceptance.log`.
- Signed direct-sandbox Android v227 built with zero errors and three existing Yandex vendor warnings. Report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review227\Native.json`; APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox227.apk`.
- v227 installed on the isolated `HOTR_Fresh151` LDPlayer instance. At 360×640, the Shop top, final coin rows, Journey reader and reader scrolled to its actions were captured. At 900×1600, Shop and Journey reader were captured. Closing the reader returned to Journey archive with its dock. Filtered `AndroidRuntime` and `Unity` error logcat was empty. See `Verification/Evidence/JourneyDock192/Comparison.html`.

The next Shop offer or Journey chapter may still be partly visible at a scroll viewport edge, indicating more content below; swiping reveals it in full. No real purchase or story progression was performed during this visual test. A physical-phone capture remains open.
