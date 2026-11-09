# Option F font rollout — gameplay loading

5 November 2026. The active gameplay loading overlay shown immediately after Play now uses the approved font roles. The power-up tip uses Rubik 800, recovery buttons use Rubik 700, loading status and dots use Onest 700, and recovery detail uses Onest 500. A missing glyph falls back to the existing Home font. `HomeLevelFlow` passes the bound role asset to its loading component. The loading animation, tip selection, failure actions, and ready-to-board handoff are unchanged.

## Verification

- Pinned Unity 2022.3.62f3 compiled and passed `GameplayLoadingFontReview184.Run`: **455 checks** across five locales and four presentation states (Rain Seeker, Rainbow Orb, failure, no tip). The test inspects the active component's localized text, font fallback, bounded labels, and state visibility. Log: `.verification-cache/FontOptionF/GameplayLoading184_Editor2.log`.
- A temporary Android renderer fixture in signed v213 displayed the actual loading component over Home without requesting a level. LDPlayer captures at **900×1600** and **360×640** show both loading and recovery views; title, status, detail, and actions fit. See `Verification/Evidence/FontOptionF/Loading184_*.png` and `Recovery184_*.png`.
- The fixture file and metadata were moved outside the isolated Unity build's `Assets` directory before the normal build.
- Normal signed non-development v214 built with **zero errors and three existing Yandex dummy-client warnings**, SHA-256 `78e59d2942cd1a6c24feb23cc9512c3f71219f0b80ddfc3a0ac32bbd5c5b99f8`. It replaced v213 on LDPlayer and reached Home with Level 2, 3,300 coins, and 5/5 lives. Focused `Unity:E` and `AndroidRuntime:E` logs had no lines after launch.

The renderer fixture does not prove the natural Play-to-ready timing or failure/retry transaction path. Physical-device and natural-flow captures remain open.
