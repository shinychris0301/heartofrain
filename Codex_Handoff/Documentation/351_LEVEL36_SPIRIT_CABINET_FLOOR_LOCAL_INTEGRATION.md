# Review 351: Level 36 local integration

Level 36 now uses the retained Match Villains opening as a reference: a 9-column by 11-row mask with 83 active cells, 30 moves, 19 visible Spirit Boxes, ten 2×2 cabinets holding 40 bulbs, five opening bombs, and four initially covered floor cells. The three goals are 24 spirits, 40 bulbs and 79 cells to cover. The earlier authored crate/cabinet board remains available for in-progress attempts through its exact original JSON hash and graphics in `HOTR_LegacyLevels117`.

The local board uses permanent spreading floor coverage, distinct from Soil clearing. Cabinet hits are capped at two per turn for this level; that is a pacing adaptation, not a verified native rule. The reference clear used 24 assisted moves with six left. A checked local route used 26 moves with four left. Those counts do not establish equivalent human difficulty, hidden refill, spreading or power behavior. The existing Heart of the Rain obstacle and floor artwork is retained.

## Checks

- Unity 2022 candidate: `Verification/Evidence/Review351/Level36Candidate.json` — `PASS_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE`, 26 accepted actions, four moves left, all three goals zero, no terminal vacancies; opening and move checkpoints restore exactly.
- Isolated Unity 6 Android GameplayScreen on LDPlayer: `Verification/Evidence/Review351/LDPlayer/Review351_DeviceChecks.json` — `PASS_LEVEL36_ANDROID`, 26 accepted actions, four moves left, all goals zero, zero terminal vacancies, zero managed errors or exceptions. Opening, cabinet damage/clear, floor spread, terminal and later settled frames were inspected in the same evidence folder. The isolated package `com.heartoftherain.integration351` was uninstalled after testing. APK SHA-256: `95ba1d0dd4929e964c4c18b16a36125be7b127abe2824b05375148ccab91f357`.
- Integrated Unity 2022 campaign, versioned saved-attempt, graphics guard and obstacle-introduction checks passed; reports are in `Verification/Evidence/Review351/Integrated`. The campaign's Level 36 replay was updated to the checked new board path.

This is a local gameplay integration. The realme was not listed by ADB, and the hosted catalog and signed RuStore release were not updated. Levels 37–50 remain to be adapted; retained native records cover through Level 41, and the owner plans to provide Levels 42–50.
