# Shop header and Journey backdrop (review 190)

The active Shop layout placed its `title` at y=9, height 42, while the active Teams access layout places its title at y=22, height 43. Both use the Rubik major-heading role. Shop now uses y=22 and height 43 with the same 29-point font, bringing the visible Russian titles onto the same line. Its wallet, offers, navigation and checkout behavior are unchanged.

The Journey archive and story reader previously used `ArchiveBackdrop`, a patterned blue image. Rankings and the connected Teams pages use `TA_Background`, the painted village scene. Journey now binds that same existing sprite GUID and renders it as a full-screen cover. The chapter art, story panel, header bar, masks and progress logic are unchanged. The Unity 6 preparation script now copies these changed layout and binding files into isolated Android builds. The subsequent reader dock correction is documented in `191_JOURNEY_READER_DOCK_REVIEW.md`.

Verification:

- Unity 2022 `ShopReview.Validate` passed the shared background and title geometry checks at 360×640, 900×1600 and 960×540.
- Unity 2022 `JourneyReview.Validate` passed sprite identity and archive/reader cover checks at the same sizes.
- Signed direct-sandbox Android v221 built with zero errors and three existing vendor warnings (`C:\HOTR_Direct140\DirectSandbox04\Verification\Review221\Native.json`).
- Installed v221 on the separate `HOTR_Fresh151` LDPlayer instance. Inspected Shop, Teams, Rankings, Journey archive and story at 900×1600, plus Shop, Teams and Journey at 360×640. Shop and Teams title baselines align visually, and Journey shows the same village backdrop as Rankings and Teams without clipping. Filtered AndroidRuntime/Unity error logcat was empty. See `Verification/Evidence/PageHeader190/Comparison.html`.

The main LDPlayer instance had an active level and was left untouched. A physical-phone check is still open. Three screenshots captured before the separate instance was ready show the gameplay Settings modal; they are excluded from visual evidence despite their old filenames. The comparison page links only to verified v221 captures.

Later bottom dock and scroll viewport changes are recorded in `192_SHOP_JOURNEY_DOCK_VIEWPORT_REVIEW.md`; v227 is the current visual candidate.
