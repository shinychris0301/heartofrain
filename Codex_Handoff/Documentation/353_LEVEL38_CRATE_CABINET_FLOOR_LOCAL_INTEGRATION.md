# Review 353: Level 38 local integration

Level 38 now uses the retained Match Villains opening as a reference: 27 moves, 40 crates, five 2×2 cabinets containing 20 bulbs, four initially covered floor cells, and five opening bombs. The native board is **8×11**, while the approved Heart of the Rain geometry requires **nine columns**. The local adaptation is full **9×11**, with the same obstacle counts and a 95-cell spreading-floor goal instead of the native 84-cell goal. The original Heart of the Rain obstacle art is retained. The former Level 38 board and exact surface/mask are retained by hash for in-progress attempts.

The local model uses one-hit ordinary crates and two-hit reinforced crates. The native screenshots distinguish these stages but do not expose every hidden damage, bomb or spreading rule. The checked local route clears in 16 moves with 11 left; the retained native assisted run used all 27 moves. This is a substantial pacing difference. Human balance and exact reference parity remain open.

Replacing the old Level 38 stone/gate board moves the campaign's first stone to Level 40 and first gate to Level 42. Their introduction cards now follow those first appearances. Recheck those positions as Levels 39–42 are adapted.

## Checks

- Unity 2022 candidate: `Verification/Evidence/Review353/Level38Candidate.json` — `PASS_LEVEL38_CANDIDATE`, 16 accepted actions, 11 moves left, all goals zero, no terminal vacancies; opening and move checkpoints restore.
- Isolated Unity 6 Android GameplayScreen on LDPlayer: `Verification/Evidence/Review353/LDPlayer/Review353_DeviceChecks.json` — `PASS_LEVEL38_ANDROID`, 16 accepted actions, 11 moves left, all goals zero, no terminal vacancies or managed errors/exceptions. Opening, crate clear, cabinet clear, floor spread, terminal and later settled captures were inspected. Corrected preview APK SHA-256: `b06887ac84beac1e6aa0e6e1a2e404211d71f244456391160ce89494ac9ebc4b`. The isolated package `com.heartoftherain.integration353` was uninstalled after testing.
- Integrated Unity 2022 campaign, versioned saved-attempt and graphics checks passed in `Verification/Evidence/Review353/Integrated`; obstacle-introduction check passed after moving first-appearance cards. The first compiled preview had a stale harness assertion and was not used for device evidence. Automatic approval review blocked deletion of that obsolete generated APK at `E:\HOTR_BuildTemp\Review353\Level38Preview353.apk`.

This is a local gameplay integration only. The realme was absent from ADB; hosted catalog and signed RuStore release were not changed. Levels 39–50 remain to be adapted. Retained native records cover through Level 41, and the owner plans to provide Levels 42–50.
