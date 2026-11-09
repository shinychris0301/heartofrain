# Option F font rollout — out of moves and continuation

5 November 2026. The live zero-move flow uses two renderers: `NoMovesPage` for the brief notice, waiting state, end confirmation and fallback Shop, and the R3 `NoMovesOverlayView` prefab for the Continue offer. Both now use the approved Option F source-font roles. Artwork, dimensions, one-second notice timing, purchase and life-settlement rules are unchanged.

## Changes

- The active `HOTR_NoMoves/Design` asset binds the existing Option F role asset by GUID. The notice, Continue, end and Shop headings use Rubik 800; action, amount and wallet labels use Rubik 700; the offer name uses Onest 700; descriptions, warnings and statuses use Onest 500.
- Both renderers choose a prior font when an assigned font lacks a glyph. R3 reapplies roles after each offer render, including changing status and localized values. The native-page width measurement uses the same action font as its buttons.
- The Unity 6 isolated-build preparation copies these source files and the asset binding. No prefab GUID or sprite assignment changed.

## Verification

- Pinned Unity 2022.3.62f3 compiled and passed `NoMovesFontReview182.Run`: **480 font/box/state checks** across five locales, four R3 offer states, and native notice, waiting, confirmation and Shop pages. Shared Option F font and TMP atlas checks passed. The final Editor log is `.verification-cache/FontOptionF/NoMoves182_Final.log`.
- A **temporary, test-only Android fixture** in signed sandbox v208 displayed the actual `NoMovesPage` notice and confirmation plus the R3 Continue prefab over Home. Captures at **900×1600** and **360×640** show Russian text inside the existing panels. The notice remains one band, and the R3 offer, wallet, coin amount and buttons fit. The fixture did not start a level, purchase moves, change coins, or settle a life.
- The fixture script and metadata were moved outside the isolated Unity project's `Assets` directory. Normal signed non-development v209 built with **zero errors and three existing Yandex warnings**, SHA-256 `36b32ce0d5868028f6b75f7c4765e9a78523a37fb4f1422c9317f57f5951e073`, and replaced v208 on LDPlayer. It returned to Home at Level 2 with 3,300 coins and 5/5 lives. Focused `Unity:E` and `AndroidRuntime:E` log filters had zero lines after launch. The real phone was not used.

The curated captures and build receipts are in `Verification/Evidence/FontOptionF/NoMoves182/`. The v208 views are renderer evidence only: they were displayed in a timed fixture over Home, not reached by exhausting a real board. A live Android zero-move transition and real-device small-phone/tablet checks remain open.
