# Level 49 local integration — 14 November 2026

Level 49 now uses a 9-column, 11-row board with 96 active cells, 31 moves, 34 two-hit crates, 37 eggs and 87 floor targets. The board is a reference-informed adaptation of the visible post-tutorial Match Villains frame. Its guided opening Orb combination and hidden layered eggs are not represented by the available evidence, and human difficulty remains unverified.

The Unity 2022 model preflight passed with a 16-action clear and no empty settled cells. The isolated realme Android GameplayScreen cleared the board in the same 16 actions with 15 moves left, no empty cells and no logged managed errors or exceptions. The opening capture shows complete crate and egg sprites within the board. The isolated test package was uninstalled after capture. See `Verification/Evidence/Review365/Level49Preflight.json`, `Verification/Evidence/Review365/Phone/DeviceChecks.json` and the opening and terminal PNGs in that folder.

The previous Level 49 JSON and 606×606 surface/mask binding are retained in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels365`; saved attempts select them by exact configuration hash. The active board has a new campaign replay. Campaign, saved-attempt, graphics and obstacle-introduction Unity 2022 checks pass in `Verification/Evidence/Review365/Integrated`.

Level 50 remains the older active draft. The inactive reference-informed Safe candidates have not passed the clear check and are not integrated. This local change does not update the hosted catalog or a signed release.
