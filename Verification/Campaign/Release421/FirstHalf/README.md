# Levels 1–150 player pass and campaign winning replays

Unity 2022.3.62f3 played one fresh attempt on each of the first 150 catalog levels using the production GameplayScreen. The player chose from the visible board, followed the displayed lessons and used the authored free tools. It made 3,168 accepted commands, including four free tutorial actions, and received exactly one result per attempt. Every loss exhausted its original move budget. [Opening, terminal board and result for each level](Gallery.html) · [Per-level outcomes](PlayerResults.csv) · [Gesture receipts](PlayerAttempts001_150.zip)

| Levels | Won | Out of moves | No legal moves |
|---|---:|---:|---:|
| 1–50 | 36 | 14 | 0 |
| 51–100 | 19 | 31 | 0 |
| 101–150 | 6 | 44 | 0 |
| Total | 61 | 89 | 0 |

These are individual first attempts with a fixed forward-only decision policy. They describe the difficulty that policy encountered on those seeds. No paid boosters or continues were used.

The renderer checks covered 3,318 settled HUD states, 9,765 goal quantities and 259,923 active sprite/material instances. All 150 gesture sequences independently replayed to the same status, per-turn counters and final model fingerprint. The publication check scanned all 450 primary frames at the original 720 × 1600 resolution for missing-material color patches. The gallery preserves each triplet at 270 × 600 per frame. First turns on 1, 51 and 101 were also exercised at normal playback speed. The other turns used accelerated presentation. [Native checks and PNG hashes](GameplayScreenChecks.json) · [Level 1 motion](Screens/Level001-Motion.webp) · [Level 51 motion](Screens/Level051-Motion.webp) · [Level 101 motion](Screens/Level101-Motion.webp)

The two initial driver interruptions occurred between guided inputs on levels 30 and 145. The test driver had disabled input while waiting for an animation. It now re-enables it and waits for the guide to appear before following the highlighted arrow or Rocket. Both final receipts include the second guided input, terminal board and result.

## Winning replays

The production model independently cleared all 300 levels at their original budgets. For levels 1–150, 121 primary archive routes and five alternate historical routes still cleared. Native search generated 24 replacement witnesses at the corresponding primary seeds. Replaying all 150 selected witnesses from scratch validated 1,954 commands and checkpoint round trips. For levels 151–300, three existing routes per level and two additional historical handset gesture sequences all still cleared, totaling 7,000 inputs. These last two sequences were replayed in the Unity model. [Input archive for 1–150](WinningRoutes001_150.zip) · [All 602 native winning receipts](WinningRouteChecks.json)

## Reproduction

Use the existing isolated E: model project with the project's Unity Editor. From the repository root, `.venv/Scripts/python -B Verification/Campaign/Release421/FirstHalf/routes.py --check-archive Verification/Campaign/Release421/FirstHalf/WinningRoutes001_150.zip --work E:/HOTR_BuildTemp/CampaignPlayerPass300/Replay001_150` replays the published first-half winners. The earlier-input audit and optional recovery search use the same runner without `--check-archive`. [Runner](routes.py) · [Native checks](FirstHalfRouteCheck.cs)

For levels 151–300, run `Verification/Campaign/PlayerPass151_300/Regression/run.ps1 -Mode verify -UsePublished`. The real Game View harness is `Verification/Campaign/PlayerPass151_300/Gameplay/run.ps1`. Its `-Levels` option takes comma-separated level numbers and `-ProjectPath` selects the full-art Unity project. Use `-ReplayReceipts` with the semicolon-separated capture directories to compare rendered turns to the production model. [Gameplay evidence publisher](publish.py)
