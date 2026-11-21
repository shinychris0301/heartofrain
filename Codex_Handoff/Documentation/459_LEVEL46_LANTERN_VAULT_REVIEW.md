# Level 46 Lantern Vault

The Level 46 preview uses the local 90-cell Lantern Vault layout. It has 24 moves, nine four-light cabinets and two ten-section emerald pillars. Five preset Seekers were replaced with ordinary tiles using a locally authored opening.

The first cabinet hit reveals all four lights. Later matches collect the corresponding colors, and the last light releases the cabinet's four cells. The emerald pillars use the approved continuous crystal artwork and fixed bases. Pillar hits shorten the crystal without stretching the texture, and the resulting fragments scatter and fall. New tiles enter from the top.

Unity checked three pillar heights on the GPU and verified independent obstacle damage, collection counts, refill and saved-attempt recovery. The Level 37, 44 and 45 regression suites and the campaign saved-definition suite passed. The realme run used Android input for the tap outside the board and the opening swipe, then replayed a checked route at normal animation speed. It collected all 36 lights and removed both pillars in 20 moves with 4 left. Retry, cabinet light flights and falling emerald fragments passed with zero audited display or runtime faults across 4537 frames. The phone is ready for manual Level 46 play. This automated route establishes solvability. Player difficulty remains to be assessed through playtesting.

The previous Level 46 definition is archived under its original hash. The source changes are in the Level 46 JSON, the obstacle definition guards, the pillar renderer and the versioned level resolver. The separate Android preview is built from the qualified Unity 6 clone. Source model and GPU checks use the pinned Unity 2022 editor.

[Visual evidence](../../Verification/Evidence/GoldenHeart/Review459/Comparison.html)

APK `E:\HOTR_BuildTemp\Review459\GoldenHeart_GameplayReview459A.apk`

SHA-256 `0ac3a59add5da5f41a78cc3f4a144e3b5e8b94c4f6ceea7717fd253eb1a492d9`
