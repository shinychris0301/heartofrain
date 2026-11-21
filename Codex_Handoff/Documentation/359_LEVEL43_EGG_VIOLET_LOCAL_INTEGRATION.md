# Review 359: Level 43 egg and violet banks, local integration

The active Level 43 is now a full 9-column, 11-row board with 36 Rainstone Eggs in its upper four rows, 36 violets in the middle four rows, ordinary gems below, and 16 moves. It uses the original egg art added in Review 356 and the existing violet art. The previous Level 43 draft and its 606×606 board graphics are preserved in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels359`, keyed by the old JSON SHA-256 `10deb3418d544a99f0f38482b064c0e0c9e30c954dcd1e02e13139c501878b44`. The active JSON SHA-256 is `fef3234f2c5cfface2153bb03fc023e9c00ea2db87fc6fc5ad111c3c3ffb3fbd`.

The retained native Level 43 run used all 16 board moves and an owned Book shuffle. The local checked route wins in seven debited actions with nine moves left. This establishes a functioning adaptation, not matching difficulty or exact rule parity. No Book use or purchase was simulated locally.

`Verification/Evidence/Review359/Level43Preflight.json` passed 26 Unity 2022 model checks. The isolated Android APK `E:\HOTR_BuildTemp\Review359\Level43Preview359.apk` built and ran on LDPlayer. `Verification/Evidence/Review359/LDPlayer/DeviceChecks.json` records 72 opening obstacle bodies, zero vacancies, seven accepted actions, both goals cleared, nine moves left, zero terminal vacancies, and zero logged errors or exceptions. Opening and terminal screenshots in the same evidence directory were visually checked for full cell occupancy. The isolated test app was uninstalled afterward.

The integrated Unity 2022 campaign, versioned saved-level, graphics guard, and obstacle introduction checks all pass in `Verification/Evidence/Review359/Integrated`. Explicit saved-attempt checks now cover old Levels 41–43, and the graphics guard checks all three added legacy archives. Active first-introduction cards advance to Moss 44, Gate 45, Crystal 49, and Water Spirit Pod 45; absent Pail, Case and Stone cards remain usable for archived boards.

This is local source integration only. The realme phone, hosted catalog, signed release APK, human balance review, and Levels 44–50 are outstanding.
