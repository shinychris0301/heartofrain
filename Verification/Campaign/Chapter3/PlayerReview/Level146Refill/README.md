# Level 146 Turtle and bottom-side refill

The two bottom banks each have two playable cells below a gap. A refill source at the top of each bank split the outer columns. Clearing those cells produced two gems from inside the board while the Turtle could remain immediately above the gap. A prior Golden Heart run ended with one Turtle at the left gap and every other target complete. In the retained reference, the Armadillo falls through that same opening around 1:05.5. [Previous Golden Heart run](../../../ObstacleLayers/Terminals/Level146.webp) · [Retained reference recording](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_d250123d-2ce6-4c11-9550-66ed1f2f79f7/Video/MV237_20261129T144651_731300600_0001.mp4)

Level 146 now refills at the top of its nine columns. Gems and Turtles fall visibly through the gaps once the lower route is clear. The opening still has 84 playable cells, 21 moves, two Turtles, two bottles, five Emeralds, 25 crates and an 84-cell floor goal. The preceding Level 146 definition is recognized by its original hash, so compatible local Continue saves pick up the corrected refill while keeping their checkpoint and receipt. [Unity GameplayScreen opening](Opening.webp) · [Corrected level](../../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L146.json) · [Continue resolver](../../../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/VersionedLevel117.cs)

## Unity verification

| Start seed | Moves used | Moves left | Turtle deliveries | Interior gem spawns |
| --- | ---: | ---: | ---: | ---: |
| [Default 146023](../../Replays/Level146.json) | 10 | 11 | 2 | 0 of 684 |
| [Retry 246042](Level146-246042.json) | 12 | 9 | 2 | 0 of 653 |
| [Retry 346056](Level146-346056.json) | 11 | 10 | 2 | 0 of 729 |

These are deterministic Unity 2022.3.62f3 clears using taps and swaps. All five goals reached zero and every move passed a serialized checkpoint round trip. Separate paired fixtures reproduced the old behavior in the left and right lanes, then verified one Turtle delivery in each corrected lane. Detached playback revealed the new gems at the top of their columns and drew both the gems and Turtles in transit through the gap. [Native regression](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/Level146TurtleRefillVerification.cs) · [Route counts](RouteResults.json)

The standard route also cleared in the live GameplayScreen. Paired captures show ordinary gems falling through both gaps during that route. The lane fixtures show each Turtle visible mid-fall and counted at delivery. The Chapter 3 opening and Turtle worker checks also passed. [Gameplay comparison](GapComparison.webp)
