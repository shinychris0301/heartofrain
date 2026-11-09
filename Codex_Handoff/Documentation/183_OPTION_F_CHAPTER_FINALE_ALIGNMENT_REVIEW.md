# Option F Chapter 1 finale text alignment

5 November 2026. The staged Option F rollout now covers the active `ChapterCelebrationPlayer` title, chapter name, level range, speaker, story text, and Skip/Continue label. These labels use the approved Rubik/Onest roles with a font fallback for unsupported glyphs. No reward, progression, animation, or Home handoff behavior changed.

The first Android renderer capture exposed a visual defect missed by the font-box test: **“Глава 1 завершена”** touched the raised gold crest at the top of the existing plaque. The plaque asset and size are unchanged. The title, chapter name, and range now start at top offsets 30, 55, and 80 instead of 23, 51, and 76 layout units. This gives the title room beneath the crest while retaining the range within the blue panel.

## Verification

- Pinned Unity 2022.3.62f3 compiled and passed `ChapterCelebrationFontReview183.Run`: **195 font, box, and plaque-position checks** across five locales and three story beats. The geometry assertions require an 18-unit title inset and an 8-unit range bottom inset. Log: `.verification-cache/FontOptionF/ChapterCelebration183_Editor_Fix2.log`.
- Signed Android renderer fixture v210 showed the raised border/title overlap. Corrected fixture v211 showed separation at **900×1600** and **360×640** on LDPlayer. Captures: `Verification/Evidence/FontOptionF/ChapterFinale183/`.
- The fixture calls the real `ChapterCelebrationPlayer` over Home with a no-op completion callback. It does not complete Level 50, award anything, or prove the natural victory transition. The fixture script and metadata were moved outside the isolated Unity project's `Assets` directory before the normal build.
- Normal signed non-development v212 built with **zero errors and three existing Yandex dummy-client warnings**, SHA-256 `b07070f99b6d7078d63fa3d1ed09175c2cf040171efa982b89662b552fec7393`. It replaced v211 on LDPlayer and reached Home with Level 2, 3,300 coins, and 5/5 lives. Focused `Unity:E` and `AndroidRuntime:E` logs had no lines after launch.

The real Level 50 completion and a physical-device capture remain open. The Android fixture verifies this text layout only.
