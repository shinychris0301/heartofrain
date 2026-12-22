# Combination-focused difficulty by level

Unity 2022.3.62f3 played each of 100 campaign boards on 30 independently seeded openings. Each opening was played twice. The usual objective-aware player won **383/3,000** attempts. The combination-focused player won **332/3,000**, including **332** wins with at least one confirmed two-power merge. It executed **9,983** merges across **2,808** attempts. The usual player executed 6,309. [Per-stage CSV](PairedDifficulty.csv) · [All input streams, activation receipts and winning replays](PairedTrials.zip)

On 174 openings both players won. On 209 only the usual player won, and on 158 only the combination-focused player won. The two players used the same refill seed, style and initial tie-breaking seed on each opening. Their choices can change subsequent refills and cascades. Neither player spent inventory or examined future refills. Both followed the two instructed swipes on level 305. The result measures these strategies on the game model. Human difficulty would require a human sample.

The combination-focused player cleared **74 of 100 distinct stages** in its 30 attempts per board. Its largest gain was level 398, with 7 wins compared with 1 for the usual player. On level 319 the usual player won 15 times and the combination-focused player won 7. Its most frequent unfinished goals were Carts (19), Linen Sprouts (17), Syrup coverage (14). A separate set of verified winning sequences shows an in-budget combination clear on every stage. [All 100 winning combinations](WinningCombos.md)

The combination-focused player takes an available adjacent power pair, gives extra weight to matches that could create a power next to an existing one, and looks for matches that remove visible support under a power and bring two together. Both players score visible goals and use the same three styles. Every counted merge required an accepted adjacent power swap, one charged move, its expected emitted power plan, and a checkpoint round trip. The evidence records obstacles receiving damage events in the merge step separately from families encountered during the full cascade. [Study and checks](ComboPlayerStudy.cs) · [Decision rules](../Chapter6/PlayerReview/VisibleGoalStrategy.cs) · [Reproduce the two cohorts](run_paired.ps1)

The reference recording gives the number of visits, confirmed losses, interrupted loads, observed power pairs and documented inventory per level. Levels 319, 391 and 398 illustrate how targeting a pair and its following cascade affected the visible goals. [Reference playthrough compared with the fresh sample](ReferenceComparison.md)

Ratings use the 30 combination-focused attempts on each board. Consistent means 20 or more wins, Variable means 10–19, Tight means 3–9, and Very tight means 1–2. The last column lists the objectives most frequently outstanding on losses, with the number of such losses in parentheses.

| Level | Moves | Difficulty | Usual wins / 30 | Combo-focused wins / 30 | Wins with a merge | Merges across 30 attempts | Frequent unfinished goals |
|---:|---:|---|---:|---:|---:|---:|---|
| 301 | 30 | Consistent | 30 | 30 | 30 | 109 | — |
| 302 | 16 | Very tight | 3 | 2 | 2 | 69 | Guardians (28), Crates (25) |
| 303 | 19 | No sampled clear | 0 | 0 | 0 | 102 | Guardians (30), Emeralds (25), Rainlights (4) |
| 304 | 18 | No sampled clear | 1 | 0 | 0 | 68 | Spirits (30), Syrup coverage (29), Syrup Bottles (25) |
| 305 | 32 | Consistent | 30 | 30 | 30 | 114 | — |
| 306 | 17 | Very tight | 1 | 1 | 1 | 76 | Swords (29), Petals (28), unreleased Blossom Reels (14) |
| 307 | 16 | Tight | 3 | 3 | 3 | 88 | Sculptures (26), River Fish (24), Eggs (18) |
| 308 | 18 | Very tight | 2 | 1 | 1 | 91 | Volts (29), Pumpkins (27), Linen Sprouts (26) |
| 309 | 21 | No sampled clear | 0 | 0 | 0 | 76 | Guardians (30), Pumpkins (30), unreleased Blossom Reels (30) |
| 310 | 25 | Tight | 8 | 3 | 3 | 148 | Briar Plates (27), Guardians (12), Soil (8) |
| 311 | 23 | No sampled clear | 0 | 0 | 0 | 82 | Syrup coverage (30), Frost Trellis (30), Linen Sprouts (30) |
| 312 | 21 | Tight | 9 | 6 | 6 | 148 | Volts (24), Guardians (17), Snap Blooms (9) |
| 313 | 17 | Tight | 0 | 3 | 3 | 97 | Sculptures (26), Carts (23), Knights (15) |
| 314 | 25 | Variable | 9 | 12 | 12 | 169 | Volts (18), Petals (12), unreleased Blossom Reels (9) |
| 315 | 24 | Tight | 12 | 8 | 8 | 151 | Briar Plates (22), Guardians (12), Soil (2) |
| 316 | 16 | Very tight | 1 | 1 | 1 | 82 | River Fish (28), Guardians (27) |
| 317 | 25 | Tight | 1 | 4 | 4 | 151 | Soil (26), Linen Sprouts (18), Launchers (3) |
| 318 | 18 | Very tight | 1 | 1 | 1 | 81 | Frost Trellis (29), Spirits (29), Snap Blooms (24) |
| 319 | 25 | Tight | 15 | 7 | 7 | 169 | Carts (19), Linen Sprouts (17), Syrup coverage (14) |
| 320 | 21 | Tight | 2 | 5 | 5 | 89 | Locker Jewels (25), Guardians (22), Cameras (19) |
| 321 | 35 | Variable | 10 | 11 | 11 | 252 | Volts (19), Pumpkins (1) |
| 322 | 20 | Tight | 8 | 5 | 5 | 121 | Soil (25), Guardians (20), Knights (5) |
| 323 | 21 | Tight | 0 | 3 | 3 | 129 | Syrup coverage (26), Snap Blooms (23), Rainlights (20) |
| 324 | 20 | Very tight | 1 | 1 | 1 | 105 | Carts (29), Swords (29), Linen Sprouts (28) |
| 325 | 25 | Tight | 5 | 3 | 3 | 135 | Soil (27), Watch Lanterns (21), Sculptures (20) |
| 326 | 27 | Variable | 22 | 18 | 18 | 127 | Pumpkins (11), Syrup coverage (9), Snap Blooms (8) |
| 327 | 24 | Tight | 3 | 3 | 3 | 141 | Petals (27), Linen Sprouts (25), unreleased Blossom Reels (3) |
| 328 | 24 | Very tight | 4 | 1 | 1 | 79 | Syrup coverage (28), Guardians (27), Carts (25) |
| 329 | 24 | Very tight | 0 | 1 | 1 | 111 | River Fish (29), Volts (29), Guardians (27) |
| 330 | 21 | Tight | 8 | 5 | 5 | 85 | Soil (25), Linen Sprouts (20), Rose Jewel Cases (17) |
| 331 | 20 | No sampled clear | 0 | 0 | 0 | 65 | Sculptures (30), Snap Blooms (29), Emeralds (11) |
| 332 | 22 | No sampled clear | 0 | 0 | 0 | 98 | Swords (30), Guardians (27), Knights (14) |
| 333 | 23 | No sampled clear | 0 | 0 | 0 | 95 | Soil (30), Frost Trellis (29), Rainlights (29) |
| 334 | 17 | Tight | 6 | 5 | 5 | 90 | Syrup coverage (25), Linen Sprouts (20), Guardians (18) |
| 335 | 24 | No sampled clear | 0 | 0 | 0 | 92 | Volts (30), Crates (27), Rose Jewel Cases (26) |
| 336 | 20 | Very tight | 1 | 1 | 1 | 69 | Rainlights (29), Linen Sprouts (28), unreleased Blossom Reels (21) |
| 337 | 24 | Tight | 5 | 3 | 3 | 110 | Syrup coverage (27), Sculptures (22), Guardians (18) |
| 338 | 24 | Tight | 3 | 3 | 3 | 149 | Volts (27), Guardians (17), Carts (16) |
| 339 | 23 | Very tight | 0 | 2 | 2 | 112 | River Fish (28), Emeralds (15), Knights (10) |
| 340 | 21 | Tight | 13 | 9 | 9 | 168 | Briar Plates (19), Guardians (12), Petals (11) |
| 341 | 24 | Very tight | 3 | 2 | 2 | 156 | Syrup coverage (26), Linen Sprouts (25), River Fish (25) |
| 342 | 24 | Very tight | 3 | 1 | 1 | 100 | Frost Trellis (29), Carts (29), Spirits (28) |
| 343 | 17 | Very tight | 3 | 2 | 2 | 85 | Sculptures (28), River Fish (27), Guardians (25) |
| 344 | 23 | Very tight | 5 | 2 | 2 | 102 | Spirits (28), Guardians (18), Pumpkins (16) |
| 345 | 24 | Very tight | 2 | 2 | 2 | 132 | Soil (28), Watch Lanterns (27), Snap Blooms (26) |
| 346 | 23 | Very tight | 1 | 2 | 2 | 65 | Petals (27), Linen Sprouts (25), unreleased Blossom Reels (16) |
| 347 | 19 | Very tight | 4 | 2 | 2 | 108 | River Fish (28), Syrup coverage (27), Guardians (25) |
| 348 | 21 | No sampled clear | 0 | 0 | 0 | 110 | Volts (30), Linen Sprouts (29), Snap Blooms (21) |
| 349 | 19 | Very tight | 2 | 1 | 1 | 99 | Syrup coverage (29), Guardians (26), Swords (25) |
| 350 | 16 | No sampled clear | 1 | 0 | 0 | 25 | Petals (30), Locker Jewels (28), Laser Seals (25) |
| 351 | 35 | Consistent | 30 | 30 | 30 | 113 | — |
| 352 | 17 | Very tight | 5 | 1 | 1 | 50 | Pumpkins (29), Storm Bells (28) |
| 353 | 19 | Tight | 7 | 3 | 3 | 133 | Spirits (27), Storm Bells (12), Violets (1) |
| 354 | 21 | No sampled clear | 0 | 0 | 0 | 42 | Linen Sprouts (30), Storm Bells (27), unreleased Blossom Reels (27) |
| 355 | 22 | Tight | 4 | 5 | 5 | 97 | Soil (25), Rose Jewel Cases (24), Cameras (15) |
| 356 | 21 | Very tight | 3 | 1 | 1 | 135 | Crates (27), River Fish (27), Knights (6) |
| 357 | 16 | Very tight | 0 | 1 | 1 | 73 | Syrup coverage (29), Guardians (26), Swords (26) |
| 358 | 23 | Very tight | 0 | 1 | 1 | 96 | Snap Blooms (29), Carts (28), Volts (28) |
| 359 | 24 | No sampled clear | 0 | 0 | 0 | 114 | Spirits (30), River Fish (29), Frost Trellis (27) |
| 360 | 23 | Very tight | 5 | 2 | 2 | 91 | Syrup coverage (27), Storm Bells (21), Coins (17) |
| 361 | 21 | Tight | 5 | 5 | 5 | 118 | River Fish (23), Guardians (20), Snap Blooms (16) |
| 362 | 17 | Very tight | 2 | 2 | 2 | 60 | Soil (28), Knights (23), Storm Bells (23) |
| 363 | 24 | Very tight | 3 | 2 | 2 | 83 | Syrup coverage (28), Linen Sprouts (22), Spirits (15) |
| 364 | 16 | No sampled clear | 0 | 0 | 0 | 46 | Petals (29), Volts (29), Guardians (25) |
| 365 | 27 | No sampled clear | 1 | 0 | 0 | 100 | Soil (30), Locker Jewels (29), River Fish (28) |
| 366 | 17 | Very tight | 1 | 1 | 1 | 111 | Syrup coverage (29), River Fish (20), Storm Bells (11) |
| 367 | 18 | No sampled clear | 1 | 0 | 0 | 95 | Crates (30), Spirits (20), Snap Blooms (16) |
| 368 | 23 | No sampled clear | 2 | 0 | 0 | 101 | Sculptures (30), Guardians (27), Frost Trellis (21) |
| 369 | 24 | Very tight | 2 | 1 | 1 | 143 | Crates (28), Syrup coverage (27), Carts (25) |
| 370 | 23 | Tight | 4 | 3 | 3 | 142 | Volts (27), Coins (15), Knights (14) |
| 371 | 28 | Variable | 10 | 14 | 14 | 144 | Linen Sprouts (16), River Fish (6), Rainlights (5) |
| 372 | 16 | Very tight | 2 | 1 | 1 | 96 | Guardians (29), Storm Bells (28), Frost Trellis (11) |
| 373 | 17 | No sampled clear | 0 | 0 | 0 | 87 | Syrup coverage (30), Pumpkins (26), Storm Bells (22) |
| 374 | 20 | Tight | 4 | 4 | 4 | 91 | Soil (26), Sculptures (26), Carts (23) |
| 375 | 18 | Very tight | 1 | 1 | 1 | 44 | Petals (29), Rainlights (29), Watch Lanterns (28) |
| 376 | 20 | No sampled clear | 0 | 0 | 0 | 39 | Crates (30), Storm Bells (30), Knights (25) |
| 377 | 18 | No sampled clear | 1 | 0 | 0 | 47 | Linen Sprouts (30), Volts (30), Swords (29) |
| 378 | 18 | Tight | 10 | 3 | 3 | 91 | Syrup coverage (27), Guardians (7), Launchers (3) |
| 379 | 22 | Tight | 0 | 3 | 3 | 93 | Sculptures (27), Snap Blooms (24), Emeralds (16) |
| 380 | 25 | Tight | 5 | 5 | 5 | 133 | Briar Plates (25), Guardians (20), River Fish (16) |
| 381 | 25 | Very tight | 1 | 2 | 2 | 166 | Knights (28), Emeralds (5), Launchers (3) |
| 382 | 19 | No sampled clear | 0 | 0 | 0 | 78 | Sculptures (30), Carts (29), Storm Bells (27) |
| 383 | 18 | Tight | 6 | 3 | 3 | 88 | Petals (27), Guardians (24), Crates (20) |
| 384 | 20 | Very tight | 2 | 2 | 2 | 77 | Soil (28), Rainlights (26), Frost Trellis (25) |
| 385 | 20 | No sampled clear | 0 | 0 | 0 | 38 | Laser Seals (30), Linen Sprouts (30), Violets (29) |
| 386 | 19 | Very tight | 3 | 2 | 2 | 110 | Rainlights (27), Guardians (22), Pumpkins (14) |
| 387 | 28 | No sampled clear | 1 | 0 | 0 | 134 | Volts (30), Swords (27), Crates (11) |
| 388 | 18 | Very tight | 2 | 2 | 2 | 105 | Linen Sprouts (28), Syrup coverage (26), Storm Bells (20) |
| 389 | 22 | Very tight | 1 | 1 | 1 | 75 | Spirits (29), Guardians (27), Frost Trellis (27) |
| 390 | 16 | No sampled clear | 0 | 0 | 0 | 54 | Briar Plates (30), Storm Bells (29), Crates (27) |
| 391 | 21 | No sampled clear | 0 | 0 | 0 | 19 | Guardians (30), River Fish (30), Swords (30) |
| 392 | 17 | No sampled clear | 0 | 0 | 0 | 53 | Rainlights (30), Volts (30), Carts (29) |
| 393 | 19 | Tight | 0 | 3 | 3 | 96 | Sculptures (27), Storm Bells (26), Launchers (11) |
| 394 | 16 | Tight | 6 | 4 | 4 | 104 | Frost Trellis (26), Storm Bells (23), Knights (17) |
| 395 | 25 | Tight | 7 | 6 | 6 | 158 | Guardians (24), Soil (9), Rose Jewel Cases (8) |
| 396 | 17 | Very tight | 1 | 1 | 1 | 65 | Swords (29), Snap Blooms (28), Storm Bells (28) |
| 397 | 16 | Tight | 2 | 4 | 4 | 78 | Volts (25), Spirits (24), Storm Bells (23) |
| 398 | 20 | Tight | 1 | 7 | 7 | 101 | Syrup coverage (22), Linen Sprouts (18), Syrup Bottles (1) |
| 399 | 16 | Very tight | 1 | 1 | 1 | 75 | Swords (29), Carts (28), Storm Bells (24) |
| 400 | 16 | No sampled clear | 0 | 0 | 0 | 26 | Cameras (30), Emeralds (30), Frost Trellis (30) |

## Combinations used

Each entry counts one accepted two-power swap that emitted the matching activation plan. The two Rocket orientations share one label.

| Power-up pair | Usual strategy | Combination-focused strategy |
|---|---:|---:|
| Rocket + Bomb | 1244 | 1492 |
| Bomb + Bomb | 493 | 550 |
| Rocket + Rocket | 837 | 1266 |
| Orb + Rocket | 578 | 618 |
| Orb + Bomb | 309 | 289 |
| Orb + Orb | 112 | 100 |
| Seeker + Rocket | 559 | 1245 |
| Seeker + Bomb | 230 | 717 |
| Seeker + Seeker | 64 | 146 |
| Orb + Seeker | 330 | 331 |
| Golden Seeker + Rocket | 410 | 1006 |
| Golden Seeker + Bomb | 198 | 672 |
| Golden Seeker + Seeker | 682 | 1186 |
| Orb + Golden Seeker | 234 | 256 |
| Golden Seeker + Golden Seeker | 29 | 109 |

On the 20 timed-Syrup boards, a separate .NET replay of the compiled Unity runtime checked both forward cohorts. It verified 38,208 floor events across 213,883 board steps in 1,200 attempts. Every coverage event added one active cell, both surrounding floor snapshots matched the emitted events, and the remaining-floor counter matched the uncovered cell count. Every replay reproduced its native terminal fingerprint. [Replay receipts](PairedTrials.zip) · [Floor checks](FloorPlayback/Program.cs)
