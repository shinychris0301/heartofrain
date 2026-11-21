# Review 333 — Level 23 local gameplay

## Result

Level 23 now uses a reference-informed 9-column, 10-row board with 82 active cells, 34 moves, 40 violet obstacles, six 2×2 rainlight cabinets (24 lights), and a 74-cell floor objective. Eight central right-side floor cells start uncovered by pieces. A one-time free Axe clears violet column 2 before the first ordinary move. It does not spend a move or owned Axe stock; its used state is checkpointed. This is a HOTR adaptation of the retained reference run's *owned* Cannon, not an assertion that the reference granted a free tool. The 900×1600 opening comparison is in [Comparison.html](../../Verification/Evidence/Review333/Comparison.html).

The prior Level 23 (`dcecc6982c98542250db7fcfe9834158110f0824d1152d9f8cacdc8982cd39e1`) and its board graphics are retained in `Resources/HOTR_LegacyLevels333`. `VersionedLevel117` selects them for unfinished attempts by configuration hash. Moss and gate introductions moved to their next actual appearances, Levels 27 and 25.

## Verification

- Unity 2022 candidate model: `PASS_LEVEL23_CANDIDATE`, 65 checks. The checked route uses 18 actions, wins with 16 moves left, restores every settled checkpoint exactly, and ends with no empty cells. The dynamic board surface and mask are both 606×670 pixels for 9×10 cells.
- Isolated Unity 6 Android preview on LDPlayer: `PASS_LEVEL23_ANDROID`, 18 accepted actions, all three goals cleared, 16 moves left, zero vacant cells, zero managed errors or exceptions. Opening, free Axe, damaged cabinet, floor spread and terminal captures are retained in `Verification/Evidence/Review333/LDPlayer`. It uses `com.heartoftherain.integration333`, leaving the production app untouched.
- The same isolated preview passed on the realme RMX3938: `PASS_LEVEL23_ANDROID`, 18 accepted actions, all goals at zero, 16 moves left, zero vacancies, zero managed errors or exceptions. Physical opening, damaged-cabinet, floor-spread and terminal captures are retained in `Verification/Evidence/Review333/Realme`; the 720×1600 opening and cabinet frames show no board-edge clipping.
- After local integration, Unity 2022 campaign, versioned saved-attempt, legacy graphics, and obstacle-introduction checks all passed. Reports are in `Verification/Evidence/Review333/Integrated`.

## Limits and next work

The reference evidence is one AI-assisted completion, not a human difficulty study. HOTR uses its covered-floor propagation mechanic and a free opening Axe; these are visible, playable adaptations rather than exact Match Villains rule parity. The scripted device run does not establish human difficulty or long-session performance. This local change does not switch the hosted level catalog or produce a signed RuStore update. Level 24 is the next board to review.
