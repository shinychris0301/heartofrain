# Sculpture and Launcher objective counters

On signed build 408, level 249's last move began with three sculptures. The first collection reduced the visible count twice. The counter subsequently displayed a completion check, then **−2** and **−3**, before the settled board restored the correct check. The model collected exactly three sculptures on that move and awarded the win correctly. [Signed Android frames](../../Release408/Features/Chapter5/Timing/L249-LastObjective-Spatial.webp), [recording](../../Release408/Chapter5Android/L249-LastObjective.mp4)

The board model creates an obstacle removal and schedules a collection flight for a completed Sculpture or Launcher. The HUD previously credited both the removal and the flight. Its shared presentation method now credits these two families once on the flight's arrival. Removing an extra obstacle after the quota has been met leaves the displayed count at zero. The same model and saved attempts drive both replays. [HUD implementation](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs), [model collection and timing](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeObstacles.cs)

The Unity 2022.3.62f3 test replays the original Android input sequence and seed for each level. It builds each real playback phase, compares the displayed count against the starting count minus arrived flights at 120 samples per second, and checks both sides of the actual collection arrivals. It also checks a normal Crate removal and surplus Sculpture and Launcher removals after their quotas reach zero. [Native regression](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFiveGoalFlightVerification.cs), [source, log and fixture hashes](Native.json)

| Runtime | Level and family | Moves | Goal arrivals | Display samples | Mismatches | Lowest shown |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 408 | 249 Sculpture | 14 | 6 | 9,560 | 1,618 | −3 |
| Corrected | 249 Sculpture | 14 | 6 | 9,560 | 0 | 0 |
| 408 | 250 Launcher | 10 | 1 | 4,043 | 469 | −1 |
| Corrected | 250 Launcher | 10 | 1 | 4,043 | 0 | 0 |

Both corrected routes reached their original win states, and all three control cases passed. These measurements are from the native Unity Editor. [Before](Before.json), [after](After.json)

## Signed Android retest

The production-signed 0.9.220 (409) APK cleared both levels on the same Android test guest using newly assigned seeds. The recordings show each goal changing at the visible collection impact and retaining its completion check through the remaining cascades. [Signed build receipt](../Build.json) · [Frame-by-frame verification](Android409Review.json)

| Level | Goal | Moves used | Visible sequence | Signed evidence |
| --- | --- | ---: | --- | --- |
| 249 | Sculpture | 13 of 22 | 6 → 5 → 4 → 3 → 2 → 1 → ✓ | [All six collection impacts](L249-SculptureCounter409.webp) · [Signed clear](../Chapter5Android/L249.json) |
| 250 | Launcher | 14 of 22 | 1 → ✓ | [Collection and later checked frames](L250-LauncherCounter409.webp) · [Signed clear](../Chapter5Android/L250.json) |

On level 249, the last two Sculptures reached their counter at 4.026944 and 6.014044 seconds in the final-move clip. The main clip shows a positive **2** at both 81.096500 and 81.113544 seconds. The automatic reader misclassified those two pulse frames as negative. The original frame crops resolve the numeral. [Sculpture clip readings](Android409Sculpture.json) · [Move and collection correlation](Android409SculptureCorrelation.json)

On level 250, the incoming Launcher is alongside the goal icon with **1** still visible at 33.434756 seconds. The next encoded frame shows the arrival flash and check at 33.471611 seconds. Later checked frames remain visible through the final board. [Launcher clip readings](Android409Launcher.json) · [Move and collection correlation](Android409LauncherCorrelation.json)

The independent corpus review found a mismatch for Sculpture and Launcher across 100 routes. The other seven families with overlapping removal and collection events reached their expected totals in all 732 playback phases tested. [Cross-family audit](../../Release408/Chapter5Android/Planner/FrozenGoalOwnership.md)
