# Loading artwork and player testing for levels 151–300

The app's startup scene now displays the supplied winter festival illustration with the decorated spruce. Unity rendered the English and Russian loading states across five portrait sizes and exercised four startup routes. The source PNG, live texture and capture hashes are in the loading review. [Phone and tablet captures](Loading/README.md)

## What the player tests cover

The rendered pass played all 150 boards to a result through the Unity GameplayScreen. Its 3,313 accepted gestures produced 18 wins and 132 move-limit losses. It checked the HUD at every opening and after every move, including the remaining moves and visible objectives. The player followed the displayed first-visit gestures and chose subsequent actions from the settled board. [Opening, terminal and result screenshots](Gameplay/Gallery.html) · [Gestures and validation](Gameplay/README.md)

An independent, goal-aware player played 30 separately seeded attempts per level on the Unity board model. Each decision used only visible board state. A second check played one first visit per level with a file-backed profile. It reopened each failed attempt's saved board and submitted each win or loss twice to check that rewards and lives changed once. The sample measures these automated strategies. Human success rates require play sessions with people. [Results by level](Checks/PerLevel.csv) · [Attempt outcomes and winning inputs](Checks/PlayerReceipts.zip) · [Profile settlements](Checks/FirstVisits.json)

| Levels | Wins in 1,500 goal-aware attempts | Levels cleared at least once | Zero wins in 30 attempts each |
| --- | ---: | ---: | --- |
| 151–200 | 402 | 43 of 50 | 151, 159, 160, 172, 176, 186, 194 |
| 201–250 | 254 | 35 of 50 | 202, 204, 206, 208, 209, 210, 215, 218, 221, 223, 225, 238, 240, 241, 242 |
| 251–300 | 303 | 42 of 50 | 252, 260, 264, 271, 272, 282, 283, 291 |

Across these three player passes, **122 of 150 levels cleared at least once**. Level 159 cleared in the rendered run, and level 238 cleared on its file-backed first visit. Level 269, which had no forward-only win in the earlier Chapter 6 study, cleared on its 25th and last move. Levels 258 and 276 also cleared once each in the 30-attempt sample. On level 247 one player ran out of moves with all numeric counters at zero and a Blossom Reel still on the board. The petal objective stays open until the reel releases and the resulting petals are collected. [Seeded outcomes and winning inputs](Checks/PlayerReceipts.zip)

A separate regression replayed winning solutions on the standard opening and both configured retry seeds for every level. All 450 cleared within their original move allowances and survived a serialized checkpoint restore after every move. Some solutions used search during preparation. [Configured winning routes](Regression/README.md)

Two of the visible-player witnesses also ran through the app’s Home screen using disposable local profiles. The level 269 win opened the M67 celebration, awarded 50 coins and one star, and returned to Home. On level 282 the player saw the Continue offer for five moves at 900 coins. Declining it charged one life and opened Retry. Reopening both profiles confirmed the saved results. [Home celebration and Continue captures](Home/README.md)

All three chapter audits matched the original opening ledgers. Chapters 4, 5 and 6 contain 4,311, 4,162 and 4,288 playable cells respectively. The comparisons include board masks, obstacle anchors, objectives and move allowances. [Chapter 4](../Chapter4/ReferenceAudit.json) · [Chapter 5](../Chapter5/ReferenceAudit.json) · [Chapter 6](../Chapter6/ReferenceAudit.json)

## Obstacle checks

| Obstacle | Interaction tested |
| --- | --- |
| Frost Trellis | A contact damages a pane, a missed move heals it, and connected shattering reveals the payload with a goal credit for each pane. [Recorded interactions](../Chapter4/PlayerReview/FrostTrellis.md) |
| Blossom Reel | Hits wind the reel. Its release travels down the lane, deposits petals and crosses a Coil or a gap. [Recorded interactions](../Chapter4/PlayerReview/BlossomReel/README.md) |
| Watch Lantern | The lantern captures a power beside it. A held tap costs no move. A direct hit frees the power, and the lantern can relight after a paid move. [Recorded interactions](../Chapter4/PlayerReview/WatchLantern/README.md) |
| Spring Reservoir and River Fish | Four contacts open a reservoir. Its two-cell capsules fall together, lose their lids, and release fish. Only the fish’s final collection counts toward the goal. The route check tracks spawns, falls, credits and checkpoint restoration across all 21 Chapter 5 fish levels. [Contact and gravity comparison](../Levels151_250Playtest/Obstacles/Reservoir.md) |
| Snap Bloom | An exposed flower catches a neighboring power that falls, forms or arrives from a starter grant. A subsequent release returns its stored power kind. [Capture and saved-game evidence](../Levels151_250Playtest/SnapBloom.json) |
| Briar Plate | The first direct strike raises the thorns. Ordinary adjacent matches leave them standing. The second direct strike collects them once. [Reference and Unity captures](../Levels151_250Playtest/Obstacles/FlowerAndPlate.webp) |
| Linen Sprout | Three independent hits release the sprout. The checks cover adjacent matches touching two sides, intact falls, vault and foliage reveals, finite inlet supply and goal credit. [Source interactions](../Chapter6/Effects/Parity/README.md) |

On level 261 the combined Orb now stays at the swipe destination. The partner’s lane refills and can create a second Orb before the converted Rockets launch. The reference freed eight sprouts. The standard Golden Heart seed freed nine and the two retry seeds freed five and four. Refill colors and the directions of individual Rockets still differ between the games. [Current comparison](Obstacles261/README.md)

The broader player sample found a crash on turn 13 of level 282. A Turtle rolled toward an Orb that was already firing and tried to claim the same activation. The Turtle now stops at that occupied cell while the combo completes once. The original player’s 24-move attempt reached its move limit on replay. [Level 282 inputs and final board fingerprint](Obstacles261/Level282.json)

## Changed app files

- The launch scene uses the updated illustration through its existing asset reference. [GoldenHeart_Loading.png](../../../Unity/Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Loading.png)
- The M46 board resolver owns the combo merge, refill and match order. The power planner and renderer consume the resulting state and draw the existing merge animation. [BoardModel.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [LivePowerPlan.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/LivePowerPlan.cs) · [ReviewPlan.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/ReviewPlan.cs) · [BoardPresentation.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [EffectResourcesPure.cs](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/EffectResourcesPure.cs)
- The Turtle checks whether an Orb is already firing before claiming a power in its lane. The GameplayScreen input code also exposes the existing pointer handler to the Editor playtest. [AdvancedObstacleRulesPure.cs](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/AdvancedObstacleRulesPure.cs) · [GameplayScreen.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)
