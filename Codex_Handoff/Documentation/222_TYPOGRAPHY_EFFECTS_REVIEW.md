# Review 222 — text outline and shadow coverage

7 November 2026. The user requested a stronger text treatment for main-tab labels, page titles, and Journey/Story chapter controls, then asked for a lighter treatment on the gameplay End Level and Out of Moves dialogs. The final values reflect that distinction. Text remains live and localized; no font spacing, wording, layout art, or gameplay rule was changed.

## Cause and changes

- The shared `OutlinedUiText` pass had missed Journey because `JourneyPage` creates its own text nodes. It now styles only action labels, selected dock text, chapter number/title, and Story reader headings. Ranking row names and scores are excluded from the action pass.
- Page titles on Shop, Journey, Rankings, Teams, Daily Gift, Rain Cup, and Wellworks use the existing Rubik TMP material with a wider gold glyph outline (`0.42`) and deeper navy underlay (`-0.85`, dilate `0.16`). The atlas is rebound by `PageHeaderMaterialSetup.Build` when importing the isolated Unity 6 Android copy. Settings and the legacy Ranking title use the corresponding uGUI emphasis.
- Tab labels use a 1.35–2.0 logical-pixel outline and a 110/255 navy lower shadow. Ordinary action labels retain the lighter shared treatment.
- The active Settings → End Level confirmation is `EndLevelModal`, separate from the out-of-moves confirmation in `NoMovesPage`. The active Continue offer is the `NoMovesOverlayView` prefab. Each now receives a *moderate* modal treatment: outline up to 1.65 logical pixels and navy shadow alpha 80/255 at 0.8 pixel downward. The brief Out of Moves notice uses the same treatment.
- Applying effects only modifies generated text vertices. Character/word spacing and the approved button and panel images are unchanged. Reapplying the helper reuses an existing non-outline `Shadow` instead of stacking components.

## Verification

- Unity 2022.3.62f3 source project batch compile exited 0 with no `error CS` or `warning CS` in `Unity/Logs/Typography222_SourceCompile.log`.
- The isolated signed Android test build v279 passed with zero player build errors/warnings. [Native279.json](../../Verification/Evidence/Typography222/Native279.json) records its version and SHA-256. This is a sandbox test APK, not a published RuStore update.
- v279 installed over v276 on a realme RMX3938 at 720×1600. The phone retained Level 14, 2,950 coins, and four lives on upgrade. Physical captures cover [Journey](../../Verification/Evidence/Typography222/PhoneJourney279.png), [Story](../../Verification/Evidence/Typography222/PhoneStory279.png), [Shop](../../Verification/Evidence/Typography222/PhoneShop279.png), [Rankings](../../Verification/Evidence/Typography222/PhoneRanks279.png), [Teams](../../Verification/Evidence/Typography222/PhoneTeams279.png), and [End Level](../../Verification/Evidence/Typography222/PhoneEndLevel279.png). The title, selected dock label, and action lettering fit their bounds on this device.
- A real Level 14 attempt was played to zero moves without buying moves. The [recording](../../Verification/Evidence/Typography222/PhoneOutOfMoves279.mp4) shows one [brief notice](../../Verification/Evidence/Typography222/PhoneNotice279.png), followed by the [Continue offer](../../Verification/Evidence/Typography222/PhoneOffer279.png), without panel overlap. The [out-of-moves end confirmation](../../Verification/Evidence/Typography222/PhoneOutOfMovesConfirm279.png) has the moderated title and button effect. Tapping Keep Playing returned to Continue with the board intact; no 900-coin purchase or life loss was triggered by this review.
- [Comparison.html](../../Verification/Evidence/Typography222/Comparison.html) groups the native captures. The v278 emulator End Level capture is included only to show why the v279 modal stroke was reduced; it has a different screen width and is not a pixel parity baseline.

## Remaining scope

The final shared TMP title material is visually checked on the four main pages above; Daily Gift, Rain Cup, and Wellworks have the same material binding but were not recaptured on v279. Other language lengths and tablet safe areas still need routine device review. No payment, ad, or social-service behavior is asserted by this typography check.
