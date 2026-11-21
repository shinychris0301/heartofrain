# Review 412 — Level 7 reference and baseline checks

16 November 2026. Level 6 was approved; this review stops at Level 7.

The retained Match Villains observations show a full 9-column × 10-row board, 30 moves, 63 one-hit Violet targets across the upper seven rows and 27 regular tiles below. The current source agrees, including all 27 observed starting colors. The first gesture clears exactly three adjacent beds at (3,3), (4,3), (5,3), leaving 29 moves and 60 targets. First four recorded goal counters agree; the first refill agrees pixel-classification-wise, while the second refill differs in six positions and the fifth recorded swap is rejected locally. Complete reference sequence parity is not claimed.

Native Unity 2022.3.62f3 passes 538 assertions covering adjacency, fixed bodies, invalid swaps, checkpoints, controlled Rocket/Bomb/Rain/Golden contacts and the unchanged 11-action default-seed route. That route removes all 63 targets with 19 moves left. A first verification fixture mistakenly used atlas ID 6 as the Bomb model ID; the corrected fixture uses 21. This was a test-fixture error, not a gameplay fix.

The review412 Android preview passes the physical realme and dedicated LDPlayer tests: one actual Android OS reference swipe, an explicit fresh-board reset, then the eleven checked GameplayScreen handlers at normal playback speed. No managed errors/exceptions, Violet motion, invalid/overdue bodies, or goal/HUD mismatch frames. Final board occupancy is 90. These checks defer terminal settlement and do not certify human difficulty, the main wallet/rewards, the hosted catalog or all reference refill policies.

The baseline design still used isolated padded bell-flower sprites, visible spaces between them, and a fixed purple petal/glow image. The owner raised those visual gaps and requested grass-green flower beds. Review 413 supersedes this presentation; Review 412 is retained as before/reference evidence. No level data or clearing rules changed here.

Evidence: `Verification/Evidence/GoldenHeart/Review412/Comparison.html`, `NativeChecks.json`, `ReferenceColorComparison.json`, physical `Phone/DeviceChecks.json`, and `LDPlayer/DeviceChecks.json`. The main production app/profile were kept separate. Level 8 has not started.