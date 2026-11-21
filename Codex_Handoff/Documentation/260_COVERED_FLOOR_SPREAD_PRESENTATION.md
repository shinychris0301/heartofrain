# Review 260 — covered-floor spread presentation

10 November 2026. The original covered-floor sprite from Review 259 is project-integrated for the isolated Level 4 candidate. This review improves how a newly covered cell appears during gameplay. The candidate remains isolated; the active Level 4, APK and hosted catalog were not changed.

## Change

`GameplayScreen.UpdateFloor` now keeps a reusable set of covered cell keys and a playback-clock start time for each new cell. The opening seed appears immediately. Cells added by a settled board phase reveal over 0.22 seconds with a smooth opacity curve, staying at exactly one-cell size. Existing covered cells retain their visual state across snapshots. Reloading another level clears all reveal state. The model applies coverage and updates the objective independently of this visual transition; no animation callback awards progress.

The retained reference shows Level 7 Violets as an unswappable field of 63 floral blockers above three gem rows; its first accepted swap changes the visible goal from 63 to 60 and opens three cells. This establishes the next artwork and behavior candidate, but not its full HP, propagation, refill or power-contact rules. Violet mechanics were not invented or activated in this review.

## Verification

- [Native Unity Play Mode](../../Verification/Evidence/Review260/FloorGameplay_Checks.json) used the actual `GameplayScreen` with the isolated reference-observed floor candidate. It sampled the new coverage at about 0.32 opacity ([transition capture](../../Verification/Evidence/Review260/FloorGameplay_Reveal_390x844.png)), confirmed full opacity after settling ([settled capture](../../Verification/Evidence/Review260/FloorGameplay_AfterGuidedTurn_390x844.png)), and checked that the live moss Level 4 reload has no floor renderer or reveal state. The guided move remains 30/76 to 29/73 with four covered cells; the HUD still binds the floor icon.
- [Native Editor baseline](../../Verification/Evidence/Review260/Native_Checks.json): 535 passed, zero failed. No C# compile warnings or errors appeared in these runs.

## Next gate

Before making this obstacle playable in a shipped level, resolve the Review 256–258 Level 4 refill and power topology gap, test alternate player paths and saves, inspect the tutorial and objective on Android, and run the archived-level history gate. The native Unity captures do not establish Android visual parity. For Violets, first record enough accepted moves and power contacts to define a reliable rule, then create original sprite/HUD art and an isolated level candidate.
