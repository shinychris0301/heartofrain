# Gameplay objective icons, move count, and booster controls

## Larger objective numbers

Objective counts now use a taller text area, larger white digits, and stronger navy edging. The count stays anchored to the visible lower-right corner and fits longer values within its own slot. Unity verified readable rendered digits, pulsing counts, clear neighboring icons, and panel margins at three screen sizes.

- [Live gameplay with larger counts](../../Verification/Evidence/GoldenHeart/Review489/Level50_Objectives.png)
- [Five-goal narrow-screen check](../../Verification/Evidence/GoldenHeart/Review489/Native/GoalOptics106/Goals_FivePeak_ru_360.png)
- [Unity HUD layout report](../../Verification/Evidence/GoldenHeart/Review489/Native/GoalOptics106.json)

## Larger objective icons and corner counts

The current objective layout fits each icon by its visible artwork. It uses up to 74 layout pixels in taller slots and the available width in crowded rows. Each count sits at the lower-right corner of its own artwork. The layout keeps the count's pulse inside its slot. The board cache also preserves the coin texture used by the objective panel after a Safe opens.

Unity passed 26,545 layout checks, including five-goal layouts at three screen sizes and the objective definitions for all 50 levels. The floor-icon retry suite passed 65 checks. Live gameplay captures show the tall Guardian in Level 45 and the coin icon after the Safe opens in Levels 15 and 50.

- [Four-objective gameplay capture](../../Verification/Evidence/GoldenHeart/Review488/Level50_Objectives.png)
- [Five-goal narrow-screen check](../../Verification/Evidence/GoldenHeart/Review488/Native/GoalOptics106/Goals_FivePeak_ru_360.png)
- [Unity HUD layout report](../../Verification/Evidence/GoldenHeart/Review488/Native/GoalOptics106.json)
- [Live gameplay capture report](../../Verification/Evidence/GoldenHeart/Review488/ObjectiveGameplayChecks.json)

## Earlier layout and booster restoration

The objective icons fit by their visible artwork. Each icon has room above its lower-right count, including when the count pulses. Removing the slot mask preserves the filtered artwork edges. The move number uses the same font, white fill, and navy outline as the objective numbers.

The four booster buttons use the original app's ivory frames, separate outer contours, selected frames, and round navy stock badges. Stock still shows a number or a plus sign, and the buttons still disable while the board resolves.

Unity 2022.3.62f3 passed 24,390 checks across 225 HUD layouts, including 18 GPU layouts at three screen sizes and the bundled objectives for all 50 levels. The floor-icon retry and rebind checks passed for Levels 49 and 50. The original booster sprites, stock values, selected state, and the move number style are covered by the HUD test.

- [HUD rendering checks](../../Verification/Evidence/GoldenHeart/Review482/Native/GoalOptics106.json)
- [Level 50 gameplay capture](../../Verification/Evidence/GoldenHeart/Review482/Level50_GameplayHUD_390x844.png)
- [Restored booster panels and counter styling](../../Verification/Evidence/GoldenHeart/Review482/Native/GoalOptics106/GameplayHud_OriginalBoosters.png)
- [Floor objective retry checks](../../Verification/Evidence/GoldenHeart/Review482/FloorRetry/RetryFloorHudChecks.json)
