# Turtle level re-check under the chained-power refill rule (doc 486)

1 December 2026. The owner approved option 2 in doc 486. On Turtle levels, the board refills between chained power-ups only in two cases: a Rocket set off by the Rocket that just fired, or a Turtle that actually rolled or crossed. Levels 51–56 were re-recorded separately (see doc 486). This package covers the other 16 Turtle levels: 59, 60, 64, 67, 76, 78, 88, 90, 94, 98, 108, 114, 126, 133, 138 and 146.

Tool: `Unity/Assets/HeartOfTheRain/Verification/Editor/TurtleChainRecheck486.cs` (`Run`, `Trace`).

## Files

| File | Content |
| --- | --- |
| `baseline.json` | Every current recording verified under the original rule (B and C switched off temporarily) |
| `option2.json` | Every current recording verified under option 2, and each seed re-solved for 45 s |
| `baseline-solve.json`, `baseline-long.json` | The same seeds solved under the original rule (45 s; 4 min for Level 146) |
| `option2-long.json`, `option2-146-deep.json` | Option 2 solves for Levels 138 and 146 (4 min), and Level 146 with its retry seeds (10 min) |
| `Routes.json` | 37 winning play-throughs under option 2. All 37 reproduce under the live model. |

Sources of the current recordings:

- `Chapter2Draft/CheckedReplays.json`
- `Chapter2Draft/Level0NNDeviceReview/Native/CurrentReplays.json`
- `Chapter2Reference/LateModelReview/Replays.json`
- `Chapter2Draft/AssetReview074_100/GameplayReplays.json`
- `Chapter3/Replays/LevelNNN.json`
- `Chapter3/PlayerReview/Build378Routes/LevelNNN.json`

These files were not rewritten. Other checks pin them by hash. 20 of the 54 were already out of date under the original rule:

- levels 59, 60, 67 and 90
- the `CheckedReplays` entry for 64
- the Build 378 player routes for 108 and 126

They went out of date through later model changes, before this rule. Under option 2, all 54 diverge.

## Result

Each row is the same solver with the same time limit, under each rule. Moves left are the budget minus the actions used.

| Level | Seed | Budget | Original rule | Option 2 |
| --- | --- | --- | --- | --- |
| 59 | 67723 / 167742 / 267756 | 22 | 15 / 15 / 15 | 15 / 14 / 16 |
| 60 | 67820 / 167839 / 267853 | 23 | 13 / 12 / 15 | 14 / 12 / 12 |
| 64 | 68208 / 168227 / 268241 | 18 | 12 / 12 / 12 | 11 / 12 / 12 |
| 67 | 68499 / 168518 / 268532 | 24 | 13 / 16 / 16 | 14 / 16 / 16 |
| 76 | 85821 / 185840 / 285854 | 23 | 11 / 13 / 13 | 16 / 15 / 15 |
| 78 | 88079 / 188098 / 288112 | 17 | 11 / 9 / 8 | 10 / 6 / 8 |
| 88 | 88257 / 188276 / 288290 | 17 | 7 / 9 / 8 | 4 / 9 / 7 |
| 90 | 90257 / 190276 / 290290 | 21 | 10 / 13 / 14 | 13 / 13 / 11 |
| 94 | 94257 / 194276 / 294290 | 26 | 14 / 15 / 15 | 13 / 14 / 13 |
| 98 | 98257 / 198278 / 298290 | 23 | 0 / 3 / 1 | 0 / 1 / 3 |
| 108 | 108023 | 22 | 8 | 10 |
| 114 | 114023 | 21 | 6 | 7 |
| 126 | 126023 | 25 | 7 | 8 |
| 133 | 133023 | 23 | 9 | 9 |
| 138 | 138023 | 21 | 5 | 8 |
| 146 | 146023 | 21 | 14 (4 min) | no win found in 10 min; best line ends one Turtle short |
| 146 | 246042 / 346056 (retry) | 21 | not run | 9 / 13 |

Over the 35 seeds won under both rules, the mean change is +0.06 moves. The largest drops are 3 moves, on 60, 78, 88 and 90.

Level 146's opening seed is the only clear regression: the solver wins it under the original rule but not under option 2. Its retry seeds win. This needs an owner decision.

Not done: no device test. These are solver play-throughs, not human play.
