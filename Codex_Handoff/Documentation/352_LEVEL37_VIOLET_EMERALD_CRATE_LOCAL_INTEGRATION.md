# Review 352: Level 37 local integration

Level 37 now uses the retained Match Villains opening as a reference: a full 9-column by 11-row board, 17 moves, 48 violet cells, five vertical five-section emerald pillars, 15 crates, and five opening bombs. The original Heart of the Rain art remains in use. The former Level 37 board and its exact surface/mask are retained by their original hash for in-progress attempts.

The local crate HP is two and violet HP is one. Native screenshots confirm the first native move reduces the violet counter from 48 to 42, but do not establish every hidden damage or combo rule. The checked local route clears in eight moves with nine left; the retained native assisted run cleared in 11 moves with six left. The first local bomb pair reduces violet from 48 to 15, a substantial pacing difference. Do not claim exact reference parity or human difficulty balance from this automated route.

The removal of the old Level 37 crystal moved the campaign's first crystal to Level 43, so its introduction card now appears at Level 43. If later reviewed boards change that first appearance, recheck the index.

## Checks

- Unity 2022 candidate: `Verification/Evidence/Review352/Level37Candidate.json` — `PASS_LEVEL37_CANDIDATE`, 8 accepted actions, nine moves left, all goals zero, no terminal vacancies; opening and move checkpoints restore.
- Isolated Unity 6 Android GameplayScreen on LDPlayer: `Verification/Evidence/Review352/LDPlayer/Review352_DeviceChecks.json` — `PASS_LEVEL37_ANDROID`, 8 accepted actions, nine moves left, all goals zero, no terminal vacancies, zero managed errors/exceptions. Opening, damaged and cleared crates, shortening pillars, terminal and later settled captures were inspected. APK SHA-256: `525fcfa2856030014e41a7a7b5cd3ff388ca754efd90cc69e4683f20cfb23b62`. Package `com.heartoftherain.integration352` was uninstalled after testing.
- Integrated Unity 2022 campaign, versioned saved-attempt, graphics guard and obstacle-introduction checks all pass in `Verification/Evidence/Review352/Integrated`.

This is a local gameplay integration only. The realme was absent from ADB; hosted catalog and signed RuStore release were not changed. Levels 38–50 remain to be adapted. Retained native records cover through Level 41, and the owner plans to provide Levels 42–50.
