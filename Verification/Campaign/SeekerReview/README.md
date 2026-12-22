# Rain Seeker and Golden Seeker · Levels 1–500

16 December 2026 · Unity 2022.3.62f3 · [Level 455 frames](Gallery.html) · [Obstacle survey](Coverage/README.md) · [Winning routes](Routes/README.md)

**The same 13,340 power inputs exposed 385 targeting errors before the fix and none after it.** The controlled survey used the Unity game assembly under .NET 10. Separate Unity Editor runs cleared all 500 stages and verified 700 retry routes. These are automated playthroughs. The only rendered sequence in this review is the level 455 reconstruction. No Android package was built or installed.

## What changed for the player

| Situation | Previous behavior | Current behavior |
| --- | --- | --- |
| Blueprint | Any covered square could attract a flight and release a remote pin. A delivered Rocket could sweep across a column of pins but count once for the sheet. | Seekers aim at live pins. Each child and its payload remove at most one head from each stack they actually contact. The sheet protects the contents until the wave ends. |
| Several hits on one obstacle | A four-cell obstacle with one hit left could take two reservations. Golden + Rocket always sought different lanes. | The plan accounts for launch hits, remaining health, covers, color slots, collection limits and previous payloads. A second Rocket can revisit a useful lane at a different landing cell. |
| Layers and powers | Empty cells with clearable layers were overlooked. A camera-bound power competed directly with an exposed body. | Damageable bodies and pins come first, then exposed layers. Indirect progress such as freeing a power or triggering a movable Turtle precedes ordinary powers and gems. |
| New fish | A capsule immune during its creation wave could land over Snow on the way to a Seeker hit. | Fish and both cells of a capsule avoid pending destinations when another placement fits. The reservation uses the actual contact time, with a small tolerance for simultaneous arrivals. |

A cell can be a valid layer target even when it shows a tile or power. A protected new power, a queued power, an immune body, a delivery jar and a takeoff cell are excluded. Flight destinations stay distinct. In 116 survey inputs another hit could have helped at an already used coordinate. The distinct-cell rule still applies. The two-Golden swap creates five children. Extra children dissolve when no destination remains.

## Level 455

The [earlier replay](../Chapter10/PlayerReview/Level455/Payload/Payload.json) reproduced attempt 2, move 10 with ten remaining pins. The Golden Seeker and vertical Rocket swap originally sent the second flight to bare paper in column 9 and removed only two pins. The [updated move](Gallery.html) reaches rows 2 and 10 of column 5. All ten pins release across six positions in the first wave. No covered Emerald, Camera or Syrup bottle loses a layer in that wave. The visible board is reconstructed. The original refill state was unknown, so refills use the authored seed.

This change covers Seeker takeoffs, flights and payloads. The [previous comparison](../Chapter10/PlayerReview/Level455/README.md) still describes the discrepancy with standalone Rockets and ordinary matches. No layout, obstacle count, move budget, art or reward data changed.

## Verification

| Evidence | Coverage | Result |
| --- | --- | --- |
| [Unity campaign](UnityCampaign.json) | 500 winning routes, 6,764 inputs | 3,661 Seeker activations and 8,187 flights |
| [Unity retries](UnityRetries.json) | Two retries each for levels 151–500, 10,262 inputs | 5,702 Seeker activations and 12,412 flights |
| [Managed survey](Coverage/Commands.csv) | 13 input types, 30 authored obstacle families, 52,225 assigned flights | 579 bare-paper landings before, zero after. Both level 414 Snow conflicts cleared. |
| [Recorded route comparison](Routes/Summary.json) | 1,206 unchanged old input sequences | All openings matched. All 372 initial board differences began on a Seeker turn. |

Unity checks each input against the recorded board fingerprints and requires a win. The [archive](Routes/VerifiedRoutes.zip) contains the same 1,200 paths. Of the 500 main paths, 452 use the default seed and 48 use prior recorded seeds. Level 455 cleared in 14, 14 and 10 moves out of 23. The solver can look ahead at refills, so these numbers establish solvability only. The level 50 connected QA route needed a new ending. Its superseded standalone replay was already stale and remains archived.

The [family breakdown](Coverage/Families.csv) distinguishes damage from collections, unlocking and triggering. Of 52,225 assignments, 49,365 showed an obstacle, layer, binding or Turtle response. The remaining 2,860 went to ordinary powers or gems without a skipped legal alternative. Five triggered Turtles on level 289 curled in place after earlier Turtles occupied their lanes. See [the trace](Coverage/TurtleTrace.json). No test guarantees every random board or cascade.

## Reproduce

Run these commands separately from the project root on E with the Unity project closed. The script runs one Editor at a time. A new capture goes in a timestamped subfolder when the original frames exist.

```powershell
.\Verification\Campaign\SeekerReview\RunUnity.ps1 -Mode Campaign
.\Verification\Campaign\SeekerReview\RunUnity.ps1 -Mode Retries
.\Verification\Campaign\SeekerReview\RunUnity.ps1 -Mode Capture
```

[Original Editor tests](Before.json) passed before the fix. The expanded suite adds the level 455 and 414 scenarios, vacant Soil, camera binding and a one-hit cabinet. The [controlled survey](Coverage/README.md) and [route checks](Routes/README.md) include their own managed commands. The Unity assembly used for verification has SHA-256 `0c09efab131a2e7b7cda03ce744a05fb259901c560be10ebb44836faa8354af8`.

## Source

- M46 runtime changes are in `LivePowerPlan.cs`, `BoardModel.cs`, `ReviewPlan.cs` and `GoldenSeekerComboPlan.cs`.
- M48 partials are in `ChapterNineObstacleRules.cs`, `SpringReservoirRules.cs` and `StormBellRules.cs`. Storm Bell retains its separate targeting weights.
- Verification uses `PlayerRegressionSuite.cs`, `Editor/SeekerTargetPriorityVerification.cs` and `Editor/Seeker455Capture.cs` with its metadata.
