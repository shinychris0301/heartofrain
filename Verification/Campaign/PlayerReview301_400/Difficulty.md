# Difficulty by level, 301–400

Each rating describes unboosted attempts in the Unity model by an automated player choosing from the visible board. Three decision styles share each fresh-seed sample equally. They recognize legal combinations and read visible objectives. A human clear rate would require human playtests.

Each level received 30 initial attempts. The CSV separates the initial sample from any 120-attempt follow-up. The rating uses the combined sample. Consistent clear means at least two thirds won, Variable at least one third, Tight at least 10%, and Very tight fewer than 10% with at least one clear. No Unity sample clear means all three strategies exhausted their moves on every trial. The LDPlayer column reports a separate forward touchscreen attempt with its own reservation. Saved routes and targeted Android replays are excluded from both sets of win counts.

The goals column counts losses in which each objective remained. A pending Reel can keep the level open while the Petals counter is zero. The reference column shows prior board losses and moves spent on the recorded win. Starting bonuses can differ across the two apps. The solved-route column in the CSV gives the standard seed’s winning move count. The solver could inspect future refills. The CSV also retains earlier sample totals for comparison. Chapter 7 previously used three decision styles and Chapter 8 used a simpler visible-board strategy over eight seeds per level.

Two level 363 attempts exposed a Syrup Bottle crash in the original run. Replaying those seeds with the correction reached the move limit after 24 accepted moves each. The other 2,998 initial attempts reproduced their outcomes and terminal board fingerprints. The table uses the corrected cohort. [Level 363 reproduction and fix](ObstacleReview.md#level-363)

[Per-level CSV](Difficulty.csv) · [Native attempt records](DifficultyTrials.zip) · [Reference playthrough index](../../Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.html)

## Levels 301–350

The initial sample cleared 239 of 1,500 attempts. The follow-up cleared 27 of 1,200 attempts. LDPlayer recorded 6 wins in 50 terminal attempts.

The recorded reference player cleared levels 309, 311 without a recorded board loss. The three Unity strategies exhausted their moves on every native trial at those levels.

| Level | Moves | Unity difficulty | Unity wins / trials | Median moves left on Unity wins | LDPlayer · moves used | Most frequent unfinished Unity goals | Reference · prior losses / moves on win |
| ---: | ---: | --- | ---: | ---: | --- | --- | --- |
| [301](../Chapter7/Gallery.html#level301) | 30 | Consistent clear | 30/30 | 12.0 | Won · 18 | — | 0 / 25 |
| [302](../Chapter7/Gallery.html#level302) | 16 | Very tight | 2/30 | 2.0 | Out of moves · 16 | Guardians (28/28); Crates (24/28) | 4 / 13 |
| [303](../Chapter7/Gallery.html#level303) | 19 | Very tight | 1/30 | 0 | Out of moves · 19 | Guardians (29/29); Emeralds (28/29) | 1 / 19 |
| [304](../Chapter7/Gallery.html#level304) | 18 | Very tight | 1/30 | 1 | Out of moves · 18 | Syrup coverage (29/29); Spirits (28/29) | 5 / 18 |
| [305](../Chapter7/Gallery.html#level305) | 32 | Consistent clear | 30/30 | 21.0 | Won · 16 | — | 0 / 20 |
| [306](../Chapter7/Gallery.html#level306) | 17 | Very tight | 1/30 | 0 | Out of moves · 17 | Petals (27/29); Swords (27/29) | 2 / 17 |
| [307](../Chapter7/Gallery.html#level307) | 16 | Very tight | 2/30 | 1.5 | Out of moves · 16 | Sculptures (28/28); River Fish (23/28) | 4 / 9 |
| [308](../Chapter7/Gallery.html#level308) | 18 | Very tight | 1/30 | 5 | Out of moves · 18 | Pumpkins (29/29); Volts (29/29) | 0 / 13 |
| [309](../Chapter7/Gallery.html#level309) | 21 | No Unity sample clear | 0/150 | — | Out of moves · 21 | Guardians (149/150); Pumpkins (146/150) | 0 / 17 |
| [310](../Chapter7/Gallery.html#level310) | 25 | Tight | 8/30 | 1.5 | Out of moves · 25 | Briar Plates (22/22); Guardians (13/22) | 0 / 23 |
| [311](../Chapter7/Gallery.html#level311) | 23 | No Unity sample clear | 0/150 | — | Out of moves · 23 | Linen Sprouts (150/150); Syrup coverage (149/150) | 0 / 23 |
| [312](../Chapter7/Gallery.html#level312) | 21 | Tight | 5/30 | 3 | Out of moves · 21 | Volts (25/25); Guardians (10/25) | 1 / 19 |
| [313](../Chapter7/Gallery.html#level313) | 17 | Very tight | 11/150 | 1 | Out of moves · 17 | Sculptures (138/139); Carts (124/139) | 2 / 16 |
| [314](../Chapter7/Gallery.html#level314) | 25 | Tight | 7/30 | 3 | Out of moves · 25 | Volts (20/23); Petals (18/23) | 0 / 20 |
| [315](../Chapter7/Gallery.html#level315) | 24 | Variable | 19/30 | 3 | Out of moves · 24 | Briar Plates (10/11); Guardians (8/11) | 4 / 22 |
| [316](../Chapter7/Gallery.html#level316) | 16 | Very tight | 2/30 | 2.5 | Out of moves · 16 | Guardians (28/28); River Fish (22/28) | 3 / 13 |
| [317](../Chapter7/Gallery.html#level317) | 25 | Tight | 3/30 | 5 | Won · 25 | Soil (27/27); Linen Sprouts (26/27) | 2 / 24 |
| [318](../Chapter7/Gallery.html#level318) | 18 | Very tight | 1/30 | 4 | Out of moves · 18 | Frost Trellis (29/29); Spirits (29/29) | 1 / 15 |
| [319](../Chapter7/Gallery.html#level319) | 25 | Variable | 13/30 | 2 | Won · 24 | Linen Sprouts (13/17); Syrup coverage (12/17) | 2 / 21 |
| [320](../Chapter7/Gallery.html#level320) | 21 | Very tight | 2/30 | 3.0 | Out of moves · 21 | Locker Jewels (28/28); Guardians (23/28) | 1 / 20 |
| [321](../Chapter7/Gallery.html#level321) | 35 | Variable | 11/30 | 4 | Out of moves · 35 | Volts (19/19) | 1 / 35 |
| [322](../Chapter7/Gallery.html#level322) | 20 | Tight | 7/30 | 1 | Out of moves · 20 | Soil (23/23); Guardians (17/23) | 2 / 20 |
| [323](../Chapter7/Gallery.html#level323) | 21 | Tight | 3/30 | 3 | Out of moves · 21 | Syrup coverage (26/27); Snap Blooms (25/27) | 0 / 16 |
| [324](../Chapter7/Gallery.html#level324) | 20 | Very tight | 2/30 | 2.5 | Out of moves · 20 | Swords (28/28); Carts (27/28) | 1 / 19 |
| [325](../Chapter7/Gallery.html#level325) | 25 | Tight | 8/30 | 2.5 | Out of moves · 25 | Soil (22/22); Sculptures (20/22) | 3 / 21 |
| [326](../Chapter7/Gallery.html#level326) | 27 | Variable | 18/30 | 3.0 | Out of moves · 27 | Syrup coverage (12/12); Snap Blooms (4/12) | 1 / 26 |
| [327](../Chapter7/Gallery.html#level327) | 24 | Very tight | 2/30 | 1.5 | Out of moves · 24 | Linen Sprouts (28/28); Petals (28/28) | 0 / 24 |
| [328](../Chapter7/Gallery.html#level328) | 24 | Very tight | 1/30 | 0 | Out of moves · 24 | Syrup coverage (29/29); Guardians (27/29) | 7 / 17 |
| [329](../Chapter7/Gallery.html#level329) | 24 | Very tight | 1/150 | 0 | Out of moves · 24 | River Fish (149/149); Volts (148/149) | 2 / 23 |
| [330](../Chapter7/Gallery.html#level330) | 21 | Tight | 6/30 | 2.5 | Won · 15 | Soil (24/24); Rose Jewel Cases (16/24) | 1 / 18 |
| [331](../Chapter7/Gallery.html#level331) | 20 | Very tight | 1/150 | 1 | Out of moves · 20 | Sculptures (149/149); Snap Blooms (141/149) | 0 / 15 |
| [332](../Chapter7/Gallery.html#level332) | 22 | Very tight | 1/30 | 0 | Out of moves · 22 | Swords (29/29); Guardians (25/29) | 2 / 21 |
| [333](../Chapter7/Gallery.html#level333) | 23 | Very tight | 4/150 | 0.0 | Out of moves · 23 | Soil (146/146); Frost Trellis (142/146) | 2 / 23 |
| [334](../Chapter7/Gallery.html#level334) | 17 | Very tight | 1/30 | 1 | Out of moves · 17 | Syrup coverage (29/29); Guardians (20/29) | 5 / 13 |
| [335](../Chapter7/Gallery.html#level335) | 24 | Very tight | 1/150 | 1 | Out of moves · 24 | Volts (149/149); Crates (122/149) | 2 / 22 |
| [336](../Chapter7/Gallery.html#level336) | 20 | Very tight | 2/30 | 4.5 | Out of moves · 20 | Linen Sprouts (28/28); Rainlights (27/28) | 0 / 19 |
| [337](../Chapter7/Gallery.html#level337) | 24 | Tight | 8/30 | 2.0 | Out of moves · 24 | Syrup coverage (20/22); Sculptures (17/22) | 1 / 23 |
| [338](../Chapter7/Gallery.html#level338) | 24 | Very tight | 2/30 | 2.5 | Out of moves · 24 | Volts (28/28); Guardians (21/28) | 6 / 20 |
| [339](../Chapter7/Gallery.html#level339) | 23 | Very tight | 5/150 | 2 | Out of moves · 23 | River Fish (145/145); Emeralds (66/145) | 1 / 22 |
| [340](../Chapter7/Gallery.html#level340) | 21 | Consistent clear | 20/30 | 2.0 | Out of moves · 21 | Briar Plates (10/10); Guardians (7/10) | 1 / 20 |
| [341](../Chapter7/Gallery.html#level341) | 24 | Tight | 4/30 | 2.5 | Out of moves · 24 | Linen Sprouts (26/26); River Fish (26/26) | 1 / 24 |
| [342](../Chapter7/Gallery.html#level342) | 24 | Tight | 3/30 | 3 | Out of moves · 24 | Frost Trellis (27/27); Spirits (26/27) | 0 / 24 |
| [343](../Chapter7/Gallery.html#level343) | 17 | Very tight | 3/150 | 0 | Out of moves · 17 | River Fish (146/147); Sculptures (145/147) | 0 / 17 |
| [344](../Chapter7/Gallery.html#level344) | 23 | Tight | 4/30 | 1.0 | Out of moves · 23 | Spirits (26/26); Guardians (14/26) | 0 / 17 |
| [345](../Chapter7/Gallery.html#level345) | 24 | Very tight | 1/30 | 8 | Out of moves · 24 | Soil (29/29); Watch Lanterns (28/29) | 0 / 24 |
| [346](../Chapter7/Gallery.html#level346) | 23 | Very tight | 1/30 | 0 | Out of moves · 23 | Petals (26/29); Linen Sprouts (24/29) | 0 / 23 |
| [347](../Chapter7/Gallery.html#level347) | 19 | Very tight | 2/30 | 1.5 | Won · 15 | Syrup coverage (28/28); River Fish (23/28) | 1 / 15 |
| [348](../Chapter7/Gallery.html#level348) | 21 | Very tight | 1/150 | 0 | Out of moves · 21 | Volts (149/149); Linen Sprouts (133/149) | 1 / 17 |
| [349](../Chapter7/Gallery.html#level349) | 19 | Tight | 3/30 | 2 | Out of moves · 19 | Syrup coverage (27/27); Swords (24/27) | 0 / 18 |
| [350](../Chapter7/Gallery.html#level350) | 16 | Very tight | 1/30 | 1 | Out of moves · 16 | Locker Jewels (29/29); Petals (29/29) | 1 / 13 |

## Levels 351–400

The initial sample cleared 135 of 1,500 attempts. The follow-up cleared 33 of 1,920 attempts. LDPlayer recorded 5 wins in 50 terminal attempts.

Levels 354, 375 had zero wins across their Unity samples and at most one move left on their saved standard-seed win. Their recurring unfinished goals are listed below.

The recorded reference player cleared levels 376, 391 without a recorded board loss. The three Unity strategies exhausted their moves on every native trial at those levels.

The independent Android attempt cleared **level 375** in 17 of 18 moves. The three Unity strategies recorded 0/150 clears there.

| Level | Moves | Unity difficulty | Unity wins / trials | Median moves left on Unity wins | LDPlayer · moves used | Most frequent unfinished Unity goals | Reference · prior losses / moves on win |
| ---: | ---: | --- | ---: | ---: | --- | --- | --- |
| [351](../Chapter8/Gallery.html#level351) | 35 | Consistent clear | 30/30 | 23.0 | Won · 20 | — | 0 / 6 |
| [352](../Chapter8/Gallery.html#level352) | 17 | Tight | 3/30 | 1 | Out of moves · 17 | Storm Bells (27/27); Pumpkins (26/27) | 2 / 16 |
| [353](../Chapter8/Gallery.html#level353) | 19 | Tight | 5/30 | 1 | Out of moves · 19 | Spirits (25/25); Storm Bells (9/25) | 3 / 15 |
| [354](../Chapter8/Gallery.html#level354) | 21 | No Unity sample clear | 0/150 | — | Out of moves · 21 | Linen Sprouts (150/150); Storm Bells (136/150) | 1 / 19 |
| [355](../Chapter8/Gallery.html#level355) | 22 | Tight | 6/30 | 1.0 | Won · 17 | Soil (24/24); Rose Jewel Cases (22/24) | 4 / 20 |
| [356](../Chapter8/Gallery.html#level356) | 21 | Tight | 4/30 | 1.0 | Out of moves · 21 | Crates (24/26); River Fish (24/26) | 3 / 18 |
| [357](../Chapter8/Gallery.html#level357) | 16 | Very tight | 3/150 | 0 | Out of moves · 16 | Syrup coverage (147/147); Swords (136/147) | 1 / 16 |
| [358](../Chapter8/Gallery.html#level358) | 23 | Very tight | 1/150 | 0 | Out of moves · 23 | Volts (149/149); Snap Blooms (147/149) | 2 / 23 |
| [359](../Chapter8/Gallery.html#level359) | 24 | Very tight | 1/30 | 0 | Out of moves · 24 | Spirits (29/29); River Fish (28/29) | 1 / 18 |
| [360](../Chapter8/Gallery.html#level360) | 23 | Very tight | 1/30 | 3 | Won · 22 | Syrup coverage (29/29); Coins (24/29) | 1 / 18 |
| [361](../Chapter8/Gallery.html#level361) | 21 | Tight | 9/30 | 3 | Won · 20 | River Fish (20/21); Guardians (17/21) | 0 / 21 |
| [362](../Chapter8/Gallery.html#level362) | 17 | Very tight | 2/30 | 0.5 | Out of moves · 17 | Soil (28/28); Knights (27/28) | 4 / 14 |
| [363](../Chapter8/Gallery.html#level363) | 24 | Tight | 3/30 | 3 | Out of moves · 24 | Syrup coverage (27/27); Linen Sprouts (19/27) | 0 / 24 |
| [364](../Chapter8/Gallery.html#level364) | 16 | Very tight | 1/30 | 1 | Out of moves · 16 | Volts (29/29); Petals (26/29) | 2 / 16 |
| [365](../Chapter8/Gallery.html#level365) | 27 | Very tight | 2/30 | 1.5 | Out of moves · 27 | Soil (28/28); River Fish (27/28) | 2 / 23 |
| [366](../Chapter8/Gallery.html#level366) | 17 | Very tight | 7/150 | 1 | Out of moves · 17 | Syrup coverage (143/143); River Fish (93/143) | 1 / 16 |
| [367](../Chapter8/Gallery.html#level367) | 18 | No Unity sample clear | 0/150 | — | Out of moves · 18 | Crates (150/150); Spirits (115/150) | 2 / 18 |
| [368](../Chapter8/Gallery.html#level368) | 23 | Tight | 5/30 | 1 | Out of moves · 23 | Guardians (25/25); Sculptures (25/25) | 7 / 18 |
| [369](../Chapter8/Gallery.html#level369) | 24 | Very tight | 1/30 | 5 | Out of moves · 24 | Crates (28/29); Syrup coverage (26/29) | 0 / 17 |
| [370](../Chapter8/Gallery.html#level370) | 23 | Tight | 5/30 | 1 | Out of moves · 23 | Volts (25/25); Coins (17/25) | 0 / 16 |
| [371](../Chapter8/Gallery.html#level371) | 28 | Tight | 8/30 | 2.0 | Out of moves · 28 | Linen Sprouts (22/22); Rainlights (4/22) | 0 / 26 |
| [372](../Chapter8/Gallery.html#level372) | 16 | Very tight | 4/150 | 0.5 | Out of moves · 16 | Guardians (146/146); Storm Bells (143/146) | 2 / 13 |
| [373](../Chapter8/Gallery.html#level373) | 17 | Very tight | 2/150 | 1.0 | Out of moves · 17 | Syrup coverage (148/148); Pumpkins (139/148) | 2 / 15 |
| [374](../Chapter8/Gallery.html#level374) | 20 | Very tight | 2/30 | 1.0 | Out of moves · 20 | Soil (28/28); Sculptures (27/28) | 1 / 19 |
| [375](../Chapter8/Gallery.html#level375) | 18 | No Unity sample clear | 0/150 | — | **Won · 17 of 18** | Petals (150/150); Watch Lanterns (149/150) | 2 / 16 |
| [376](../Chapter8/Gallery.html#level376) | 20 | No Unity sample clear | 0/150 | — | Out of moves · 20 | Crates (150/150); Storm Bells (149/150) | 0 / 18 |
| [377](../Chapter8/Gallery.html#level377) | 18 | Very tight | 1/30 | 3 | Out of moves · 18 | Linen Sprouts (29/29); Swords (29/29) | 0 / 18 |
| [378](../Chapter8/Gallery.html#level378) | 18 | Tight | 5/30 | 1 | Out of moves · 18 | Syrup coverage (25/25); Guardians (12/25) | 3 / 17 |
| [379](../Chapter8/Gallery.html#level379) | 22 | Very tight | 2/30 | 3.5 | Out of moves · 22 | Snap Blooms (28/28); Sculptures (28/28) | 0 / 19 |
| [380](../Chapter8/Gallery.html#level380) | 25 | Tight | 9/30 | 4 | Out of moves · 25 | Briar Plates (21/21); River Fish (17/21) | 0 / 23 |
| [381](../Chapter8/Gallery.html#level381) | 25 | Very tight | 4/150 | 2.0 | Out of moves · 25 | Knights (146/146); Emeralds (8/146) | 0 / 24 |
| [382](../Chapter8/Gallery.html#level382) | 19 | Very tight | 1/30 | 0 | Out of moves · 19 | Sculptures (28/29); Carts (27/29) | 1 / 15 |
| [383](../Chapter8/Gallery.html#level383) | 18 | Tight | 3/30 | 3 | Out of moves · 18 | Petals (26/27); Guardians (25/27) | 1 / 11 |
| [384](../Chapter8/Gallery.html#level384) | 20 | Very tight | 4/150 | 0.5 | Out of moves · 20 | Soil (146/146); Rainlights (125/146) | 0 / 20 |
| [385](../Chapter8/Gallery.html#level385) | 20 | Very tight | 2/150 | 3.0 | Out of moves · 20 | Linen Sprouts (146/148); Laser Seals (145/148) | 1 / 20 |
| [386](../Chapter8/Gallery.html#level386) | 19 | Very tight | 1/30 | 4 | Out of moves · 19 | Rainlights (28/29); Guardians (27/29) | 1 / 18 |
| [387](../Chapter8/Gallery.html#level387) | 28 | Very tight | 2/150 | 1.0 | Out of moves · 28 | Volts (146/148); Swords (133/148) | 1 / 25 |
| [388](../Chapter8/Gallery.html#level388) | 18 | Very tight | 2/30 | 0.0 | Out of moves · 18 | Syrup coverage (28/28); Linen Sprouts (28/28) | 0 / 18 |
| [389](../Chapter8/Gallery.html#level389) | 22 | Very tight | 1/30 | 4 | Out of moves · 22 | Spirits (29/29); Guardians (26/29) | 0 / 14 |
| [390](../Chapter8/Gallery.html#level390) | 16 | Very tight | 1/30 | 0 | Out of moves · 16 | Briar Plates (29/29); Crates (27/29) | 1 / 16 |
| [391](../Chapter8/Gallery.html#level391) | 21 | No Unity sample clear | 0/150 | — | Out of moves · 21 | Guardians (150/150); River Fish (150/150) | 0 / 20 |
| [392](../Chapter8/Gallery.html#level392) | 17 | Very tight | 3/150 | 1 | Out of moves · 17 | Rainlights (146/147); Carts (142/147) | 0 / 16 |
| [393](../Chapter8/Gallery.html#level393) | 19 | Very tight | 2/30 | 0.0 | Out of moves · 19 | Sculptures (28/28); Storm Bells (22/28) | 0 / 18 |
| [394](../Chapter8/Gallery.html#level394) | 16 | Tight | 6/30 | 2.0 | Out of moves · 16 | Frost Trellis (23/24); Storm Bells (23/24) | 1 / 11 |
| [395](../Chapter8/Gallery.html#level395) | 25 | Tight | 4/30 | 1.0 | Out of moves · 25 | Guardians (26/26); Soil (4/26) | 0 / 23 |
| [396](../Chapter8/Gallery.html#level396) | 17 | Very tight | 1/30 | 0 | Out of moves · 17 | Swords (29/29); Snap Blooms (27/29) | 1 / 12 |
| [397](../Chapter8/Gallery.html#level397) | 16 | Very tight | 1/30 | 5 | Out of moves · 16 | Spirits (28/29); Volts (26/29) | 0 / 15 |
| [398](../Chapter8/Gallery.html#level398) | 20 | Tight | 6/30 | 2.0 | Out of moves · 20 | Syrup coverage (24/24); Linen Sprouts (23/24) | 0 / 18 |
| [399](../Chapter8/Gallery.html#level399) | 16 | Very tight | 1/30 | 0 | Out of moves · 16 | Swords (29/29); Carts (28/29) | 0 / 12 |
| [400](../Chapter8/Gallery.html#level400) | 16 | Very tight | 1/150 | 3 | Out of moves · 16 | Frost Trellis (149/149); Storm Bells (149/149) | 7 / 15 |
