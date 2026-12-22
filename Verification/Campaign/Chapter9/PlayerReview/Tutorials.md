# Chapter 9 tutorials and boosters

See the [Android checks](README.md#boosters-and-tutorials) for the two live introductions and the separate level 430 inventory and interruption test.

The review covered levels 401–450 in Unity 2022.3.62f3. The [native receipts](Tutorials/Receipt.json) identify the source recordings, game version, 720 × 1600 captures and test results. The [Editor review](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerTutorialReview401To450.cs) uses the campaign definitions and the live GameplayScreen.

## Blueprint illustration fixed

The level 405 card told players to remove the pins but showed a bare sheet. The reference shows four pins in the example. [The corrected card](Tutorials/Tutorial405-ru.png) uses the same brass pushpins found on the game board. The pins stay attached to the illustration during its entrance and ignore touches. The three actual sheets still carry nine pins each.

| Original Unity card | Revised Unity card |
|---|---|
| [![Original level 405 card](Tutorials/Before405.png)](Tutorials/Before405.png) | [![Revised level 405 card](Tutorials/Tutorial405-ru.png)](Tutorials/Tutorial405-ru.png) |

The old image contained zero bright red pin pixels in the four corners of the plan. The new image contains 140–159 per corner. The test also checks four separate image positions and the board sprite binding.

## What appears while playing

Only [Snowman at 401](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials/Level401.json) and [Blueprint at 405](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials/Level405.json) introduce an obstacle in this range. The first-visit planner suppresses both cards on retries, previously started attempts and completed levels. All 50 definitions passed the checks for stray free-tool lessons and mandatory gestures.

The reference action journal shows Super Snitch at [414](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_fa0cf380-f1c8-4c14-b770-1c201cea58e8/Screens/20261208T220856_018212900_Continuous_L414_StartupAcknowledgeSuperSnitch_before.png), [428](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_16e78b07-d874-4748-aa85-22841fc2ada2/Screens/20261209T110615_832371400_Continuous_L428_HomeGuard.png), [443](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_3343834e-076c-4af9-91fa-099125457a30/Screens/20261209T142546_959911100_Continuous_L443_HomeGuard.png) and [450](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_7481398b-b0af-42a1-be88-d8cd4bda3680/Screens/20261209T215540_544728600_Continuous_L450_HomeGuard.png), and Super Thunderball at [431](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_90b7bc45-2282-4d31-a948-9f0b31a0d30b/Screens/20261209T121423_652251300_Continuous_L431_Startup_AcknowledgeSuperThunderball_before.png). These are activation notices on the home screen before level selection. The [tool timeline](../../../Evidence/MatchVillains237/Derived/Campaign401_500/BoosterTimelines.json) starts at 453. This review covers in-level guidance and owned tools. It makes no claim about live events or promotions.

| Card | Russian | English | Spanish | French | German |
|---|---|---|---|---|---|
| Snowman | [401](Tutorials/Tutorial401-ru.png) | [401](Tutorials/Tutorial401-en.png) | [401](Tutorials/Tutorial401-es.png) | [401](Tutorials/Tutorial401-fr.png) | [401](Tutorials/Tutorial401-de.png) |
| Blueprint | [405](Tutorials/Tutorial405-ru.png) | [405](Tutorials/Tutorial405-en.png) | [405](Tutorials/Tutorial405-es.png) | [405](Tutorials/Tutorial405-fr.png) | [405](Tutorials/Tutorial405-de.png) |

The harness creates the gameplay screen in Russian, then changes the locale for each card. The Russian move and target labels behind alternate-language cards belong to that reused screen. The test checks the card text, artwork and available space in all five languages. The Spanish samples use reduced motion. The Russian cards stayed fully visible for at least seven seconds and dismissed once. The harness closed the other eight samples after capture. A tool command during each card left stock and board state unchanged.

## Player controls and inventory

* The [Hammer](Tutorials/Level401-Hammer.png), [Axe](Tutorials/Level401-Axe.png) and [Ram](Tutorials/Level401-Ram.png) displayed their tile, column and row instructions in all five languages. All 12 repeat-button cancellations and three pause cancellations cleared the targeting shade and prompt without spending anything.
* One Hammer on a level 401 Snowman, one Axe and one Ram on level 405 Blueprints, and one Atlas shuffle on level 430 left the move budgets unchanged. Each use consumed one owned tool. A repeated confirmation after reopening the test profile preserved the single debit. Empty inventory requested a purchase without changing the board. No transaction was made.
* The board model accepted all 2,400 combinations of 50 levels, three opening seeds and 16 starting-item selections. Where Snap Blooms caught a starting item, the test checked its creation before capture. All 48 Atlas cases across the eight Blueprint levels retained covered contents. Refusing the debit preserved both stock and the checkpoint.

The screen checks call the gameplay tool-selection handler and pass board taps through its gesture handler. The other starter and Atlas cases run in the board model. These tests use isolated local profiles. The [HUD change](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/ObstacleIntroductionVisual.cs) only affects the Blueprint card.

## Reproduce

From the project root on E: with the Unity project closed, run the following commands in PowerShell.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter9/run_review.ps1 -Stage Tutorials
if ($LASTEXITCODE) { throw 'Unity tutorial review failed' }
./.venv/Scripts/python -B Verification/Campaign/Chapter9/PlayerReview/publish_tutorials.py
```

