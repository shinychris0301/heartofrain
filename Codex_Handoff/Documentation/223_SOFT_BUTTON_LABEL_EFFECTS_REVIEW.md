# Review 223 — softer button label effects

7 November 2026. The owner requested a smaller outline and shadow on action lettering in Journey chapters, gameplay Settings, End Level confirmation, Continue, and the out-of-moves end confirmation. The board-retained screen after Keep Playing is the same Continue prefab, so it receives the same treatment.

The shared `OutlinedUiText.ApplySoftAction` uses a glyph outline capped at 0.95 logical pixels with 160/255 edge opacity, and a navy shadow at 35/255 opacity offset 0.4 logical pixel downward. The prior modal action treatment reached 1.65 pixels and 80/255 shadow opacity; the earlier ordinary Journey/Settings action treatment reached 1.5 pixels and 65/255 shadow opacity. The new pass reuses existing uGUI Outline/Shadow components, without changing font assets, character spacing, label size, translations, button art, title styling, or game rules.

The pass is limited to `chapter-*-view-text` and Story reader action text in `JourneyPage`, `exit-text` and `resume-text` in `GameplaySettingsModal`, `keep-text` and `exit-text` in `EndLevelModal`, Play On and optional Shop pack button text in `NoMovesOverlayView`, and Play On / Keep attempt / End attempt buttons in the fallback `NoMovesPage`. Notice and modal titles retain their previous effect.

## Verification

- Unity 2022.3.62f3 source batch compile exited successfully; `Unity/Logs/Typography223_SourceCompile.log` has no `error CS` or `warning CS`.
- Signed sandbox Android v280 built with zero player errors/warnings. Its SHA-256 is `e5845d027c2117e67b612bfa492e339ab69b07e4b3aca583e175876af6de8ecc`; see [Native280.json](../../Verification/Evidence/Typography223/Native280.json). Two pre-existing Editor-only `CS0618` notices about `TMP_Text.enableWordWrapping` remain in the Android build log; they are outside this text-effect change.
- v280 installed over v279 on a physical realme RMX3938. Equal-size 720 × 1600 captures show Journey, Story, gameplay Settings, and End Level. The phone kept its saved Level 16 and 1,250-coin wallet; it was left in Settings with 28 moves after the visual check, without confirming Exit Level.
- v280 installed on LDPlayer at 900 × 1600. A real Level 8 attempt reached zero moves; captures show the Continue offer and out-of-moves end confirmation. Keep Playing returned to the offer with the same board and 300-coin balance. No move purchase or life loss was triggered by this verification.
- [Comparison.html](../../Verification/Evidence/Typography223/Comparison.html) groups the physical before/after pairs and the emulator flow captures.

This is a sandbox test APK, not a published RuStore update. Other language lengths and tablets were not retested for this button-only effect adjustment.

Automatic approval review rejected removal of intermediate capture PNGs from `Verification/Evidence/Typography223` with the reason “blocked by policy.” The curated captures and build receipt are linked above; the intermediate PNGs remain in that folder.
