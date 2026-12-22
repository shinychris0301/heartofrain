# Goal counter ownership on frozen build 408

Native Unity 2022.3.62f3 replayed 100 campaign routes covering levels 201–250, including all 50 Android-assigned seeds from the settled build 408 runs and the 50 authored seeds. The 1,473 accepted moves reproduced their recorded board fingerprints and ended with every objective at zero. Among the 808 compiled steps where a removed target and its goal flight shared a family and cell, the frozen display credited every Sculpture and Launcher twice. The other seven families reached the authoritative step total in every case. [Per-step CSV](FrozenGoalOwnership.csv) · [Native verifier, inputs reader and full output](FrozenGoalOwnershipAudit.zip)

| Goal | Authored overlap steps | Signed-seed overlap steps | Steps with a wrong display endpoint | Signed-seed levels with a wrong endpoint |
| --- | ---: | ---: | ---: | --- |
| Snap Bloom | 106 | 124 | 0 | — |
| Camera | 6 | 4 | 0 | — |
| Frost Trellis | 22 | 20 | 0 | — |
| Launcher | 9 | 9 | 18 | 207, 209, 212, 224, 227, 242, 247, 250 |
| River Fish | 178 | 184 | 0 | — |
| Sculpture | 31 | 27 | 58 | 202, 206, 214, 219, 234, 249 |
| Briar Plate | 20 | 14 | 0 | — |
| Syrup Bottle | 10 | 10 | 0 | — |
| Watch Lantern | 17 | 17 | 0 | — |

The audit loaded the signed 408 level definitions, board and compiled playback. For each matching event it compared the goal displayed after every scheduled removal and flight arrival within the step with the authoritative goal in that step’s ending snapshot. The presentation used each level’s actual dimensions, configured Frost walls and chapter rule flags. This isolates ownership at one step endpoint. The signed 249 and 250 films separately show the player-visible negative Sculpture and Launcher figures before the HUD returns to the correct totals. [Signed 249 terminal film](../L249-LastObjective.mp4) · [Signed 250 Launcher frames](../../Features/Chapter5/Timing/L250-Vaults.md) · [Fixed native and signed regression evidence](../../../Release409/GoalFlightHud)

Frozen M46 `BoardPresentation.cs` SHA-256 is `eadcebee99a05e2ac87269c91ae94829ff6b807576c08ce9d9078dc58bc56525`. [Full signed-seed route inputs](SignedAttemptRoutes.zip) · [Authored inputs](AuthoredRoutes.zip)
