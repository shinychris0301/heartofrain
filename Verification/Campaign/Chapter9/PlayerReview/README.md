# Levels 401–450 · Player review

[Browse the Android screens and moves](Gallery.html) · [Read the 50 difficulty assessments](Difficulty.md) · [Download the spreadsheet](Difficulty.csv) · [Inspect all 169 combinations](ComboTurns.csv)

**All 50 stages cleared on Android within the original move limits.** Each stage used at least one pair of power-ups. The 663 moves used no starting items, tools, paid continues or extra moves. These are automated replays of known winning routes. The separate difficulty study measures how often two strategies found a solution on their own.

## Where players may struggle

Nine stages had zero independent wins in 180 attempts each. Select a stage to inspect the opening, the first pair and which goals remained unfinished.

[407](Gallery.html#level407) · [411](Gallery.html#level411) · [421](Gallery.html#level421) · [426](Gallery.html#level426) · [431](Gallery.html#level431) · [433](Gallery.html#level433) · [439](Gallery.html#level439) · [441](Gallery.html#level441) · [450](Gallery.html#level450)

* On 431 the player has little space to build powers and two distant Turtles to release. The Android solution used six pairs, five involving a Rainbow Orb, and won on move 22 of 22.
* On 450 the Jewel Cases conceal 18 more Snow cells. The Android solution used four pairs and won on move 16 of 16. The recorded reference player needed a continue.
* Levels 420 and 445 each took the reference player seven losses before a win. Briar Plates were the most persistent goal in the independent attempts.

The [managed study](Summary.json) used 90 openings per stage with each of two strategies. Prioritizing goals won 418 of 4,500 attempts. Prioritizing power-up pairs won 382 of 4,500. Both strategies used combinations and neither knew future refills. These results identify stages for human playtesting. They cannot establish a human win rate. Move budgets, refills, goals and layouts are unchanged.

## What changed in the game

| Finding | Fix and evidence |
|---|---|
| A Rain Key could appear through intact Snow or reach its case before contact. | The covered part stays hidden until its own cells clear. The 0.32-second flight starts after the last covering hit. Watch [435](RainKey435.mp4) and [450](RainKey450.mp4) in Unity. |
| The Blueprint tutorial at 405 asked the player to remove pins from a drawing that showed none. | Four existing pin sprites now mark the corners. Compare the [previous card](Tutorials/Before405.png), [English card](Tutorials/Tutorial405-en.png) and [Android capture](Screens/405-Introduction.webp). |

The [obstacle report](Obstacles.md) covers 5,357 tool requests, 144 checks of protected pieces and 1,350 stress attempts. The [side-by-side openings](../Gallery.html) cover 50 masks and [241 obstacle counts](../ObstacleCounts.csv). The [motion gallery](../Motion/Gallery.html) shows debris and generated pieces. Some concealed positions, regrowth choices and pin tie breaks cannot be read from the recordings. Growth in this game follows the settled cascade. The [reference study](../ObstacleStudy.md) identifies overlapping effects and other uncertainties.

## Boosters and tutorials

Only the Snowman at 401 and the Blueprint at 405 introduced new in-level instructions. No new free booster lesson was scheduled in this range. Both cards appeared once during the Android run. The [Unity checks](Tutorials.md) cover five languages, repeat visits, interruptions, 2,400 starting selections and 48 Atlas cases with Blueprints.

In a separate Android attempt at 430, all four starting items appeared and each cost one owned item. Sending the game to the background while aiming the Hammer, Axe or Ram canceled targeting on return without a charge. Atlas kept all 10 pins. Hammer, Axe and Ram reduced the count to 9, 7 and 5 in order. Each spent one item and all 25 moves remained. See the Tools430 folder in the archive below.

## Android run and saved progress

One LDPlayer guest ran Android 14 at 900 × 1600. A separate QA package started with a local profile credited through level 400. The driver sent taps and swipes through Android and compared every accepted move with the [winning routes](../WinningReplays.zip). Levels 401, 405, 430 and 445 ran at normal speed. The other 46 accelerated board playback to 24× between decisions. This run checks inputs, state transitions and progression. It does not measure typical play time or device frame rates.

The player earned 50 stars and 2,500 coins across the stages, then collected the chapter chest once. After a cold restart the profile retained 450 stars, 6,000 coins, five lives and three of each tool and starting item. Level 451 displayed the end-of-content notice. The monitored logs recorded no app errors. The pre-existing save files in four other packages matched their original hashes. The game and guest were closed. The separate test app remains installed on the guest. The release app and phone were untouched.

* [Android results](AndroidResults.json) list per-stage moves, speed, pairs, effects and board fingerprints.
* [Device checks](DeviceChecks.json) record the APK digest, restart, log sampling, profile hashes and guest shutdown.
* [Android evidence archive](AndroidEvidence.zip) contains the opening, first pair, final input and turn records for each level, tutorial and chest captures, booster checks and restart screens. The result image can show a cascade in progress. The final turn record verifies the win and zero remaining goals.
* [Unity checks](../PlayVerification.json) cover 150 model clears, 2,011 checkpoint restores and 300 regression routes from levels 301–400. The 50 primary routes overlap the Android sample.
