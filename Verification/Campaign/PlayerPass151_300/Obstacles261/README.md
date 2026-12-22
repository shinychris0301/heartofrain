# Orb and Rocket timing on level 261

On the recorded first move, the player drags an Orb onto a horizontal Rocket. Match Villains holds the combined Orb at the destination while a tile drops into the vacated cell. That fall creates a five-blue match above the Orb. A second Orb appears before the red tiles finish converting into Rockets. Golden Heart now resolves that fall and its match before it selects cells for conversion. Both swipe directions use the gesture destination. [Source and native comparison](Level261Comparison.webp)

The source movie shows the five blue tiles at 57.2 seconds, the second Orb at 57.5 and 15 converted red tiles at 58.9. Independent recordings on levels 159, 190, 228 and 267 show a new occupant in the dragged piece's former cell during conversion. Those samples span Chapters 4, 5 and 6, include both Orb-to-Rocket and Rocket-to-Orb swipes, and show horizontal and vertical gestures. [Additional source captures](AdditionalReferenceMoves.webp) · [Videos, timestamps and sampled coordinates](Evidence.json)

| Level 261 opening | First refill in the recorded gesture | Sprouts collected in one turn | Target remaining |
| --- | --- | ---: | ---: |
| Match Villains recording | Blue, second Orb forms | 8 | 32 |
| Golden Heart standard seed 261037 | Yellow | 9 | 31 |
| Golden Heart retry seed 261109 | Blue, second Orb forms | 5 | 35 |
| Golden Heart retry seed 261173 | Blue, second Orb forms | 4 | 36 |

These are comparisons of a specific player action. The verified source setup includes the player's Bomb at (1,5), Orb at (5,8) and Rocket at (6,8), using zero-based coordinates from the lower left. All three native attempts retain their configured seed. On the standard seed three sprouts are freed by powers and six in subsequent matches. The source recording shows eight horizontal and seven vertical converted Rockets. The native standard produces five horizontal and ten vertical. The evidence establishes the refill and merge order. The reference random-number stream and its general rule for assigning each Rocket direction remain unknown.

Unity 2022.3.62f3 verified all three configured seeds in both swipe directions. Each command spent one move. Saving immediately before the action and restoring it reproduced the complete event list and final checkpoint. Every freed sprout contributed one collection. A further control put a red tile into the former Rocket cell and verified that the new occupant could be converted. The earlier-campaign control retained its original timing. The level 264, 266, 288, 291 and 296 obstacle fixtures also passed in the same native run. [Model tests](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixObstacleVerification.cs)

Three 720 × 1600 captures from the real GameplayScreen show the approved merge animation, the second Orb and the converted Rockets. The renderer uses model events for the effects. [Merge](L261-Merge.webp) · [Second Orb](L261-SecondOrb.webp) · [Converted Rockets](L261-Converted.webp) · [Capture fixture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixCampaignReview.cs)

The fresh-attempt study also caught a level 282 Turtle trying to pick up the Orb while it was already firing. The Turtle now stops at that occupied cell. On turn 13 of the retained attempt, the shell stayed at (5,7), the Orb fired from (4,7) once, and the player spent one move. The native run reached a normal loss on turn 24 and reproduced its terminal fingerprint after restoring at every turn. [Complete player replay](Level282.json) · [Attempt identity](Level282-attempt.txt) · [Deterministic regression](TurtleOrb282Verification.cs)
