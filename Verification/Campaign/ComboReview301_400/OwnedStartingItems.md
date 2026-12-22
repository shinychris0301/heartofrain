# Owned starting powers

On level 351, a first-clear player selected one Rocket and one Bomb in the pre-level screen, swiped them together on the first move and cleared all five Storm Bells in **9 of 35 moves**. The level ran at normal animation speed on the single LDPlayer guest using a staged test profile. The touches matched the expected board after all nine moves. [Android inputs and settlement](OwnedStartingItems/Android351.json)

| Android evidence | What it shows |
|---|---|
| [Preview](OwnedStartingItems/Preview.webp) · [Rocket selected](OwnedStartingItems/RocketSelected.webp) · [Both selected](OwnedStartingItems/PairSelected.webp) | Both items had two copies available. Each tap visibly added a check to its corresponding button. |
| [Opening](OwnedStartingItems/Opening.webp) · [First swipe](OwnedStartingItems/RocketBomb.webp) | The Rocket at (3, 5) and the Bomb at (2, 5) formed an adjacent pair. The first swipe used one move and emitted the combined Rocket and Bomb effect. |
| [Final turn](OwnedStartingItems/Result.webp) · [Wallet receipt](OwnedStartingItems/Android351.json) | The final resolution left 26 moves. The saved first clear advanced to 352, awarded 50 coins and one star, and left one Rocket, one Bomb, two of each other starting item and all five lives. |

## Unity checks

- On levels 301 and 351, six selections per level covered each individual item, Rocket and Bomb together, and all four items together. The game reserved the items, granted the selected kinds once and debited the owned inventory when the level started. Retrying the start after reopening the saved profile did not spend another item. Restoring the board also prevented a second grant. The adjacent Rocket and Bomb cleared level 301 in 25 of 30 moves and level 351 in 9 of 35. [Twelve starting-item receipts](OwnedStartingItems.json)
- On level 305, all 16 selections preserved both guided swipes across the authored opening and both retry openings. The first swipe exposed one end of the key and left the dial at 12. The second collected the key and turned the dial to 11. The floor count reached 67 and then 65. [Unity tutorial checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerTutorialReview301To400.cs)
- On level 301, a player spent one Golden Seeker and formed a second during play. Swapping them on turn four launched five seekers and assigned all five a destination. The recorded piece IDs distinguish the owned tile from the one created on the board. [Four-swipe Unity receipt](OwnedStartingItems/UnityGolden301.json)

The selected-item runs used fixed refill seeds to verify specific interactions. The [difficulty study](PairedDifficulty.md) used fresh attempts with no starting items.
