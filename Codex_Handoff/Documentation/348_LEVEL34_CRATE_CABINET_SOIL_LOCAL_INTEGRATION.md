# Review 348: Level 34 crates, cabinets and Soil

The retained Match Villains Level 34 opening shows 26 moves, 24 crates, six four-cell cabinets containing 24 bulbs, 24 concealed Soil targets, and five Sky Drop powers. Its assisted clear used 25 actions and one move remained. The local candidate uses the approved nine-column board, ten rows, and 75 active cells. The five opening seekers represent the visible powers; their timed Sky Drop delivery is not modeled. The exact Soil placement is inferred from the later native checkpoint, which shows Soil remaining beneath cabinets until the cabinets open.

The first candidate left an unfillable cell in the upper left after seven actions. Two extra feed cells in the upper bank fixed the refill path; the corrected candidate is the one tested and integrated. The previous Level 34 configuration and 606 by 734 art remain in `HOTR_LegacyLevels348` for exact-hash saved attempts. The first-appearance cards for cases and pods now follow the actual authored catalog at Levels 35 and 39.

## Verification

- Unity 2022 candidate: `PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE`, 12 accepted actions, 14 moves left, all three goals zero, no settled vacancies. Per-move checkpoints restore exactly and Soil does not clear through an intact cabinet. Report: `Verification/Evidence/Review348/Level34Candidate.json`.
- Isolated Unity 6 Android preview `com.heartoftherain.integration348`: APK SHA-256 `8d40defdcd487f668e605e3420a1023e7e9ed4d9c65c7d226c8b1ef8fd347c81`. LDPlayer GameplayScreen passed with 12 accepted actions, 14 moves left, all goals zero, no vacancies or managed errors. The opening, cabinet-open, Soil-clear and terminal captures are in `Verification/Evidence/Review348/LDPlayer`.
- Integrated Unity 2022 campaign, saved-attempt and graphics checks passed. The obstacle-introduction check initially found the prior case introduction at Level 34; after correcting it to the actual first appearance, Level 35, it passed 658 checks.

This is a local integration. The realme remains offline in ADB, so there is no physical-device pass. The automated route is easier than the reference assisted route and does not establish human difficulty parity. The hosted catalog and signed release are unchanged. Levels 35–50 still require reference-informed integration; retained native records currently cover through Level 41.
