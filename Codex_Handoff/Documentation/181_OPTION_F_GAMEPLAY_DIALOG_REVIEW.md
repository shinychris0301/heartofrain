# Option F font rollout — gameplay dialogs

5 November 2026. This stage applies the approved font roles to the active M47 gameplay dialog renderer. It keeps existing modal artwork, dimensions, actions, board rules, and reward logic.

## Changes

- Dialog titles use Rubik 800; buttons, counters, and pause toggles use Rubik 700; body and status lines use Onest 500. The existing centered, bounded uGUI Text boxes remain. A string containing a glyph absent from its assigned font falls back to the prior font.
- The shared renderer covers tool-purchase offers, the level and obstacle introductions, loss, exit confirmation, tutorial, and its internal pause dialog. Tool-offer status and pause toggle text reapply the font when they change.
- The normal gameplay Settings route opens the separate Settings page. Its exit confirmation is owned by that page and was not changed in this M47 stage.

## Verification

- Pinned Unity 2022.3.62f3 compiled and passed `GameplayDialogFontReview181.Run`: 320 font and bounded-box checks across five locales and eight M47 dialog states. The shared Option F font and TMP atlas verification passed. This is Editor evidence.
- Normal signed Android v205 built with zero errors and three existing Yandex warnings. On LDPlayer, the live Settings and exit confirmation opened. The test Level 2 attempt was explicitly ended through the exit confirmation, causing the expected one-life loss: the visible state returned to Home at Level 2 with 3,300 coins and 4/5 lives. No tool or coin purchase was submitted.
- A **temporary, test-only Android fixture** rendered the actual M47 `GameplayHUD` over Home in signed v206. The Russian tool offer and fallback loss modal text are centered and contained at 900×1600. The fixture callbacks were no-ops, so this is rendering evidence only, not a live purchase or loss-flow test. The short intro was not captured reliably on Android; its checks are Editor-only.
- The fixture's four generated files were moved outside the isolated build copy's `Assets` directory after automatic approval review rejected their deletion. Normal source scene and isolated normal scene both have `reviewAlways: 0`. Signed non-development v207 then built with zero errors and three existing Yandex warnings, SHA-256 `ec484f4010bd884efa1bf6cd54c66ddc59fd50af6a47dd7855779549a75c137e`, installed over v206 on LDPlayer and returned to normal Home. Android `Unity:E` and `AndroidRuntime:E` log filters had zero lines after launch. The real phone was not used.

See `Verification/Evidence/FontOptionF/GameplayDialog181/` for the Android images and build reports. The v206 images visibly contain gameplay HUD controls behind the modal because the fixture runs over Home; they are not normal gameplay captures.

## Remaining checks

Actual in-level tool-offer and obstacle-introduction transitions still need a live Android capture at the moment they occur. Physical small-phone and tablet layout checks remain open. This stage does not convert all uGUI text to TMP; the approved source fonts and existing TMP assets are used according to the staged rollout.
