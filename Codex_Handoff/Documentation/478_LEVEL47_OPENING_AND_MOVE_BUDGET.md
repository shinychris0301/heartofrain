# Level 47 opening and move budget

## Updated crate and Spirit Box placements

Rows are counted from the top and columns from the left. Spirit Boxes sit over soil in row 1, column 6, row 5, columns 6–9, and row 7, column 6. Two-hit wooden crates occupy row 4, column 4 and row 6, columns 1 and 5. The two updated cells in row 6 have no uncleared soil.

The 24-move board now requires 34 crates, 30 spirit releases, and 40 soil cells. The preceding crate-row board is archived under `HOTR_LegacyLevels484` so existing attempts keep their original obstacle placement and goals.

Unity passed 738 Level 47 checks and 795 saved-definition checks across all 50 levels. The authored-seed route cleared all objectives in 23 moves, with one remaining.

- [Opening board and goals](../../Verification/Evidence/GoldenHeart/Review484/Level47_Opening_390x844.png)
- [Level 47 checks and clear sequence](../../Verification/Evidence/GoldenHeart/Review484/NativeChecks.json)
- [GameplayScreen action and settlement results](../../Verification/Evidence/GoldenHeart/Review484/NativePlay.json)

## Crate row and exposed soil

Counting rows from the top and columns from the left, row 4 starts with a two-hit wooden crate. All nine cells of row 5 now have two-hit crates, with the previous Spirit Boxes and uncleared soil removed from that row. Row 6 has exposed soil beneath a Leaf in column 1 and a Spirit Box on soil in column 7.

The 24-move level now asks players to break 36 crates, release 30 spirits from 35 Spirit Boxes, and clear 36 soil cells. The board still has 86 playable cells. The previous board is archived under `HOTR_LegacyLevels481` for saved attempts.

Unity passed 618 Level 47 checks and 795 saved-definition checks across all 50 levels. The authored-seed route cleared the level in 19 moves with 5 remaining.

- [Opening board](../../Verification/Evidence/GoldenHeart/Review481/Level47_Opening_390x844.png)
- [Level 47 checks and clear sequence](../../Verification/Evidence/GoldenHeart/Review481/NativeChecks.json)
- [GameplayScreen action and settlement results](../../Verification/Evidence/GoldenHeart/Review481/NativePlay.json)
- [Saved-definition checks](../../Verification/Evidence/GoldenHeart/Review481/VersionedLevels117.json)

## Connected obstacle banks

The reference opening separates crates and Spirit Boxes into distinct groups. Lantern Passage now uses its own connected crate bank on the left and Spirit Box bank on the right. The two isolated boxes at row 4, column 3 and row 7, column 5 traded places with the crates at rows 5 and 6 of column 5. The uncleared soil moved with the boxes. Rows are counted from the top and columns from the left. The Water Drop at the top of column 6 and the two-hit crate at row 7, column 6 remain in their approved positions.

The board has 86 playable cells and 24 moves. The goals are 32 crates, 30 spirits and 40 soil cells. Unity passed 640 Level 47 checks, including the opening match against the crate bank and recovery of the previous placements from `HOTR_LegacyLevels480`. The 795 saved-definition checks passed across all 50 levels. The authored-seed route cleared in 16 moves with 8 remaining.

- [Revised opening](../../Verification/Evidence/GoldenHeart/Review480/Level47_Opening_390x844.png)
- [Level 47 checks and clear sequence](../../Verification/Evidence/GoldenHeart/Review480/NativeChecks.json)
- [GameplayScreen action and settlement results](../../Verification/Evidence/GoldenHeart/Review480/NativePlay.json)
- [Saved-definition checks](../../Verification/Evidence/GoldenHeart/Review480/VersionedLevels117.json)

## Sixth-column correction

The top cell of column 6 now opens with a Water Drop and is the refill entry for that column. Row 7, column 6 now holds a two-hit crate. Counting from the top left, the crate and Spirit Box exchanged rows 5 and 7 within column 6. The soil moved with the Spirit Box. Lantern Passage has 86 playable cells on the 9-column, 10-row board, with 24 moves and the existing objectives.

`HOTR_LegacyLevels479` preserves the preceding 24-move board by its exact hash so existing attempts can resume with their original placements. Unity passed 701 Level 47 checks and 795 saved-definition checks across all 50 levels. The tested seed cleared all objectives in 15 moves with 9 remaining.

- [Corrected opening](../../Verification/Evidence/GoldenHeart/Review479/Level47_Opening_390x844.png)
- [Level 47 checks and clear sequence](../../Verification/Evidence/GoldenHeart/Review479/NativeChecks.json)
- [GameplayScreen action and settlement results](../../Verification/Evidence/GoldenHeart/Review479/NativePlay.json)
- [Saved-definition checks](../../Verification/Evidence/GoldenHeart/Review479/VersionedLevels117.json)

## Earlier 24-move revision

Lantern Passage now starts with 24 moves. A Spirit Box and its soil moved from column 6, row 5 to column 3, row 4, counting from the top left. The two-hit crate previously in that spot moved to the former Spirit Box cell. This makes the box reachable by an opening match. The stepped 9-column, 10-row board contains 85 active cells and has goals of 32 crates, 30 spirit releases, and 40 soil cells.

Existing saved attempts use the prior 20-move definition from `HOTR_LegacyLevels478`. The Level 47 verification reopens that exact definition by hash, applies an opening move, and round-trips its checkpoint.

Unity 2022.3.62f3 passed 516 Level 47 checks, including opening contact, gameplay objectives, refill, and board-mask rendering. All 795 versioned-level checks passed across 50 levels. The actual GameplayScreen accepted and settled all 13 actions in the verified seeded clear, finishing with 11 moves left. The screenshots show the board renderer in Unity Editor Play Mode.

- [Opening board](../../Verification/Evidence/GoldenHeart/Review478/Level47_Opening_390x844.png)
- [Board after the first move](../../Verification/Evidence/GoldenHeart/Review478/Level47_FirstMove_390x844.png)
- [Level 47 checks and clear sequence](../../Verification/Evidence/GoldenHeart/Review478/NativeChecks.json)
- [GameplayScreen action and settlement results](../../Verification/Evidence/GoldenHeart/Review478/NativePlay.json)
- [Saved-definition checks](../../Verification/Evidence/GoldenHeart/Review478/VersionedLevels117.json)

The change is in the Unity project. The installed Android build and hosted level catalog still need a coordinated release to use this definition. The verified route covers the authored seed.
