# Review 363: Level 47 crate, spirit and floor banks

Level 47 is integrated in the local Unity campaign as a 9-column, 11-row board with 93 active cells and a six-cell center passage cutout. It has 32 two-stage crates, 44 Spirit Boxes with a 30-spirit goal, 40 floor targets, five opening Seekers and 20 moves. The retained native opening established the goals and divided-bank composition; the ninth column and exact tile pattern are local adaptations. The active JSON SHA-256 is `8e2632e16e818442f621862571046a985cb0a6f4acb4abc069cdb1e8b6f09c95`.

The former Level 47 draft remains in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels363`, keyed by JSON SHA-256 `d0f18580474223e5d94594d9bb2cb10e0731b57ca4aacb858dba834bb30132e7`. Its original 606×606 board surface and alpha mask are pinned in `Graphics.json` for saved-attempt restoration.

The Unity 2022 model report `Verification/Evidence/Review363/Level47Preflight.json` found a checked 20-action clear with zero vacancies. The isolated Android build receipt has zero errors. `Verification/Evidence/Review363/LDPlayer/DeviceChecks.json` records 20 accepted actions, all goals cleared, zero vacancies and zero managed errors or exceptions. The opening capture shows complete crate and Spirit Box sprites within their cells; the separate test package was uninstalled. Campaign, saved-attempt, original-art and obstacle-introduction checks passed in `Verification/Evidence/Review363/Integrated`.

This is a checked route, not a claim of exact native turn parity or comfortable human difficulty. It uses all 20 moves in the model route. The hosted catalog, signed release and ordinary installed app remain unchanged. Level 48 has a separate inactive candidate; Levels 48–50 are still older active drafts at this review.
