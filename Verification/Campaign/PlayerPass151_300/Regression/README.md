# Campaign route regression for levels 151–300

The Orb + Rocket timing correction changes the board after some recorded swaps. All 450 current witnesses cleared the standard opening and both configured retry seeds on every level from 151 through 300. Across 6,976 ordinary swaps and taps, each input spent one move and survived a serialized checkpoint restore. Every route finished all goals within its original budget.

| Historical route on the current model | Routes |
|---|---:|
| All original input fingerprints reproduce | 237 |
| Original gestures still clear, with updated fingerprints | 45 |
| A different sequence of gestures clears the same seed | 168 |

Every historical route that diverged included an Orb + Rocket combination. The historical JSON and ZIP inputs remain available at their original paths. The current archive contains only the 213 changed routes. Each row gives the original and current SHA-256, first divergent turn, shared gesture prefix, current move count and terminal fingerprint. [Per-route results](Results.csv) · [Current routes](CurrentRoutes.zip) · [Native verification](Verification.json)

The two signed Android gesture streams also clear on the current model. Level 249 spends 14 of 22 moves and level 250 spends 10 of 22. Those inputs come directly from the release 408 receipts. The new execution is a Unity Editor replay. [Level 249 device receipt](../../Release408/Chapter5Android/L249.json) · [Level 250 device receipt](../../Release408/Chapter5Android/L250.json)

The graphics-enabled vault check also passed on all 19 levels and all 23 doors. On level 295 the right vault opens on turn 6. The left vault remains closed with 22 Water Drops required, survives a checkpoint restore and opens on turn 10. The verifier checked the displayed quota across 696 frames. [Current level 295 playback](Vault295.json) · [Vault gallery](../../VaultFootprints/Gallery.html#quota)

## Reproduce the checks

With the staged Unity project closed, run the following from the repository root in PowerShell. A fresh E: output folder keeps the result independent of prior searches.

~~~powershell
& ./Verification/Campaign/PlayerPass151_300/Regression/run.ps1 -Mode verify -UsePublished -Work E:/HOTR_BuildTemp/PlayerPass151_300/VerifyPublishedRoutes
~~~

The verifier uses Unity 2022.3.62f3 and the live `BoardModel`. It checks the replay identity, move cost and before/after fingerprints, validates the settled board, and serializes and restores the checkpoint after each move. It also runs the Chapter 4 source mechanics gate on six standard routes. `audit` measures the old coordinates against the active model. `repair` and `frontier` search for legal continuations and can inspect future refills. The separately recorded player attempts measure difficulty. [Verifier](OrbRocketRouteReview.cs) · [Recovery search](OrbRocketFrontier.cs) · [Runner](run.ps1)

The source sets are the archived Chapter 4 replays, the Chapter 5 standards and retry archive, and both Chapter 6 archives. The Chapter 5 and Chapter 6 play and regression scripts stage current routes before running. The reservoir and source-effect gates select a current witness when one exists. [Chapter 4](../../Chapter4/Replays) · [Chapter 5 standards](../../Chapter5/Replays) · [Chapter 5 retries](../../Levels151_250Playtest/Chapter5RetryReplays.zip) · [Chapter 6 standards](../../Chapter6/StandardReplays.zip) · [Chapter 6 retries](../../Chapter6/RetryReplays.zip)
