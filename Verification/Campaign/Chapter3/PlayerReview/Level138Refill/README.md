# Level 138 Turtle and tile refill

Level 138 used eight refill entrances at the tops of the inner islands. The gravity solver split the outer columns at those points. Lower vacancies filled with new gems while the Turtle could remain stuck on the upper side of a gap. The realme showed that state with one move left and the other three goals complete. [Earlier Android capture of the same stranded position](../Android/Images/L138-OutOfMoves.webp)

The board now uses its nine top entrances. Tiles and the Turtle can fall through the gaps when their lane is clear. The falling-gem animation starts at the column entrance and stays visible across gaps. The opening still has 80 playable cells, 21 moves, one Turtle, one Seed Launcher, 24 pumpkins and 36 lamps. The Launcher continues to fire its own pods. The retained reference capture shows tiles falling through both right-side gaps during the final combo. [Unity GameplayScreen opening](Opening.webp) · [Reference capture and completion](../../../../Evidence/MatchVillains237/Derived/L138_A1_WinCheckpoint/Observation.json)

The original definition is retained by hash so the game can read an existing Continue receipt. A local Continue uses the corrected refill only when the archived and current definitions agree on all other fields. The saved board, remaining moves, goals and random state can be restored from that checkpoint. [Level configuration](../../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L138.json) · [Saved definition resolver](../../../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/VersionedLevel117.cs)

## Unity verification

| Start | Moves used | Moves left | Turtle collected on | Ordinary refills from inside the board |
| --- | ---: | ---: | ---: | ---: |
| [Default seed 138023](../../Replays/Level138.json) | 13 | 8 | 11 | 0 of 628 |
| [Retry seed 238042](Level138-238042.json) | 13 | 8 | 8 | 0 of 711 |
| [Retry seed 338056](Level138-338056.json) | 12 | 9 | 9 | 0 of 575 |
| [Copy of a realme Continue checkpoint](HandsetRecoveryRoute.json) | 3 | 2 | 3 | 0 |

These are deterministic Unity 2022.3.62f3 clears using ordinary swaps and taps. The first three runs restored the serialized state after every move and recorded exactly one Turtle delivery. The default route also cleared through the live GameplayScreen. The handset checkpoint had five moves available and was tested as a copy in Unity. [Regression test](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/Level138TurtleRefillVerification.cs)

The native regression reproduces two interior spawn heights and a stranded Turtle on each of three saved test boards. The revised boards have a single delivery, the same checkpoint on restore and correct top-entry clipping in the detached playback queue. In the actual Unity renderer, paired captures of the same falling tile and Turtle show both in their gaps on the corrected render. The campaign checks passed on all 50 Chapter 3 openings, as did the Turtle worker and previous Rocket timing fixtures. [In-game frames](GapComparison.webp)
