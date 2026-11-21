# Review 258 — Level 4 candidate path and balance check

9 November 2026. The isolated Level 4 covered-floor candidate was exercised with ordinary swaps and power taps after its recorded first tutorial move. No booster inventory, coins, paid continues, ad rewards, model injection or backend calls were used. The [native Unity model report](../../Verification/Evidence/Review258/Level4Paths_Checks.json) contains every chosen action and settled counter. This is bounded automation, not a human difficulty study or an Android test.

## Method

The new [path verifier](../../Unity/Assets/HeartOfTheRain/Verification/Editor/ReferenceLevel4Path258Verification.cs) runs six random-choice paths, six objective-seeking paths that sample up to 16 legal actions per turn, and two objective-seeking paths that evaluate every legal action after the first three recorded reference moves. It also tries the latter three policies once each under seeds 1655 and 1688, which produced the reference-cell bomb in Review 257. Every action must be accepted, consume one move, leave no empty active cells and pass model validation. Winning action lists replay from the same seed to an identical final fingerprint. A missing legal action or model fault fails the run.

## Results

| Board seed | Paths | Wins | Out of moves | Model faults |
| --- | ---: | ---: | ---: | ---: |
| Candidate 759 | 14 | 12 | 2 | 0 |
| Comparison 1655 | 3 | 3 | 0 | 0 |
| Comparison 1688 | 3 | 2 | 1 | 0 |
| **Total** | **20** | **17** | **3** | **0** |

The two random seed-759 losses ended at **one remaining covered cell** after all 30 moves. Its other random paths won after 14, 19, 22 and 24 actions. Objective-seeking paths under seed 759 won after 5–7 actions. One path following the reference's first three actions reduced the goal from 60 to 10 on move four after an early rainbow orb, then won on move five. All 17 wins replayed exactly; all 20 settled boards remained full.

The retained [reference Level 4 record](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L004.json) shows a win with 13 of 30 moves remaining. Its action accounting explicitly has one unattributed counter decrease, so this review does not assign an exact move-by-move cause to that gap. The candidate's fast optimized wins and its early orb differ from the observed reference path. A bot finding a five-move route does not prove that ordinary players will find it, nor that the level is balanced.

## Decision

Keep the candidate isolated. It is reachable and model-stable across the tested paths, but its refill sequence creates an early rainbow orb absent from the recorded reference path and its sixth recorded goal count still differs by one. Do not change the shared power rules or the active moss Level 4 to fit one automated route. The next acceptance work is a level-specific refill/balance proposal with alternate-path checks, followed by tutorial presentation and Android testing before any live cutover.
