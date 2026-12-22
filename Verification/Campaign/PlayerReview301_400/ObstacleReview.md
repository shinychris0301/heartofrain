# Obstacle review for levels 301–400

The 100 recorded opening masks match the current Unity boards. The comparison covers 8,325 playable cells and the coordinates of all 5,978 visible obstacle or exposed floor-layer cells. Every current opening snapshot matched the hash in its chapter’s reference audit. The 100 paired opening photographs and GameplayScreen captures also matched their manifests. [Chapter 7 opening comparisons](../Chapter7/Gallery.html) · [Chapter 8 opening comparisons](../Chapter8/Gallery.html) · [Per-level obstacle coverage](ObstacleCoverage.csv)

| Levels | Playable cells | Visible obstacle and exposed layer cells | Opening obstacle actors | Saved routes cleared | Actions and checkpoint restores |
|---|---:|---:|---:|---:|---:|
| 301–350 | 4,160 | 2,936 | 2,264 | 150 | 2,351 |
| 351–400 | 4,165 | 3,042 | 2,098 | 150 | 2,186 |

Chapter 8 also matched all 236 surveyed counts covering opening pieces, reserves and layers. Its ten exposed layer cells are included in the 3,042 above. The original recording obscures some regular tiles at entry. The unboosted board uses deterministic colors at 93 such positions in Chapter 7 and 67 in Chapter 8. The original Storm Bell targeting tie-breaker, several concealed key assignments and the split of some future refills across columns remain uncertain. [Chapter 7 assumptions](../Chapter7/README.md) · [Chapter 8 counts](../Chapter8/ObstacleCounts.csv) · [Reference observations and limits](../Chapter8/ObstacleStudy.md)

## Level 363

Two independently seeded attempts stopped accepting moves when a power chain rolled a Mill Cart into a Syrup Jar. The cart had already broken the jar and emitted its floor events. The end-of-chain check reconstructed the board from power events alone and threw an exception. The fix lets the cart own its two-cell spill and includes the cart’s step when rebuilding the visible floor and goal count.

| Refill seed | Failing move | Corrected result |
|---:|---:|---|
| 2155293627 | 15 | The cart exposes (0,4) and (0,5). The player completes all 24 moves. |
| 911103304 | 23 | The same two cells appear at impact. The player completes all 24 moves. |

Coordinates use Unity’s bottom-left origin. Both reported moves now reduce the floor goal by two exactly once, preserve the visible floor through every later cascade and produce identical checkpoints when replayed after Continue. Both players eventually reached the normal out-of-moves result. The evidence archive includes the original exceptions, last good checkpoints, exact input streams, corrected outcomes and native Unity regression markers. [Verification evidence](ObstacleVerification.zip) · [Permanent Unity regression](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightObstacleReview.cs)

The two original attempts also ran through the Android touchscreen on the same LDPlayer guest using QA build 0.9.233-review400.4. All 64 pieces, all goal counts and the move count matched each original pre-crash checkpoint. After the cart hit, the jar counter reached zero, the floor counter changed from 64 to 62 and the board was ready for another input. Move 15 left nine moves. Move 23 left one. The archive includes all 38 gestures, the Android state on each side of both impacts and the screenshot hashes. [Before move 15](Floor363/2155293627-Before.webp) · [After move 15](Floor363/2155293627-After.webp) · [Before move 23](Floor363/911103304-Before.webp) · [After move 23](Floor363/911103304-After.webp)

## Destruction and generated tiles

| Interaction | What the player sees in Golden Heart | Evidence |
|---|---|---|
| Crowned Guardian and Rose Jewel Case | A hit throws the bronze crown clear. Collection scatters wood and petals. The last Rain Key turns the dial before the brass corners and glass fly past the case footprint. | [Levels 301 and 305, both motion settings](../Chapter7/Effects/README.md) |
| Storm Bell and Pumpkin | The charged bell leaves four riveted housing sections behind as it flies and strikes a full row and column. The Pumpkin’s second hit separates its two shell halves and crown. | [Level 351 and 352 motion](../Chapter8/Motion/Gallery.html) · [Debris and cross-strike frames](../StormBellStudy/Effects/README.md) |
| Spring Reservoir and fish capsules | Two large capsules leave separate points on the tank. Individual fish fly from the capsule that released them and settle on their destination cells. | [Level 356 motion](../Chapter8/Motion/Gallery.html) · [Original fish-stage frames](../../Evidence/MatchVillains237/Derived/FishStagesAndOrientations356/Observation.json) |
| Blossom Reel and Rain Coil | Petals travel above the tiles before filling the swept lane. A Volt forms at the coil, travels into the board and settles as the original tile contracts. | [Levels 364 and 387 motion](../Chapter8/Motion/Gallery.html) · [Original recordings and timings](../Chapter8/ObstacleStudy.md) |
| Color Vault | The quota counter pulses on collection. The final payment throws brass and wood from the door as the chamber reveals its pieces. | [Levels 370 and 395, both motion settings](../Chapter8/Effects/README.md) |

The visual review used recorded Match Villains interactions and existing GameplayScreen captures, including the standard and reduced-motion versions. Native rule checks exercised the five-hit Storm Bell, the distant cross, chained activations, paid-tool move costs and vault releases. The per-level CSV lists the obstacle families, emitted payloads and floor events encountered across each board’s three stored routes. [Per-level coverage](ObstacleCoverage.csv) · [Reference footage index](../../Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.html)

## Test evidence

Unity 2022.3.62f3 ran both chapter verification gates and replayed all 300 stored winning input streams on the standard and two retry openings. The input streams used 4,537 ordinary swaps or taps, restored a checkpoint after each action and stayed within each stage’s move budget. A separate .NET-hosted probe exercised the compiled Unity game assembly with 2,820 opening Hammer, Axe and Ram inputs. All 2,715 accepted inputs changed board state, consumed one tool and preserved the move count. The other 105 preserved board state and inventory. [Unity markers, route reports and supplemental probe](ObstacleVerification.zip)
