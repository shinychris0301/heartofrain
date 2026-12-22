# Storm Bell, Pumpkin and Linen Sprout effects

Unity 2022.3.62f3 captured the live GameplayScreen at 720 × 1600. The Storm Bell fixture uses an eight-column, six-row board with two cabinets and one Rocket in a private catalog at slot 351. The Linen Sprout appears on campaign level 261. Both Pumpkin captures use the level 352 opening with all 44 intact Pumpkins. The editor recorded the loaded level asset's SHA-256, `1478e17dc8d112ff52e9d81e9733ef9cb7a84a10d4329300b479394213ef89f3`. Packaging verified it against the campaign JSON. [Level 352 definition](../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C08_L352.json) · [Fixture source](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightObstacleReview.cs) · [Capture manifest and image hashes](Capture.json)

The Hammer tool supplies repeatable power contacts. On the first hit, the two enamel shutters swing away and chips fly from the hinges. On the next three hits, flecks leave the open frame as the amber charge rises from the clapper through the lip to the upper casting. On the fifth hit, the frame splits into four sections. Each carries its painted rivet, two pieces of rail and a torn edge of teal lining. At the bottom of the board the feet kick upward, keeping the breakup in view as the bell flies to its target. [Original artwork](../../../../ArtSource/GoldenHeart/Chapter8/StormBell.png) · [Effect verification](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightEffectReview.cs)

In the level 353 recording, large casing sections tumble beside the released hammer at 54.2–54.6 seconds. All four arms of the electrical cross are visible at 54.7–55.1 seconds. Golden Heart keeps its cyan rays connected through the farthest contact and then fades the cross. Reduced motion uses a thinner beam and a shorter hold. Contact timing stays at 32 ms per cell. [Reference footage, starting just before the impact](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_608209df-b8dc-4a55-9c17-ea7d09d652a2/Video/MV237_20261208T061345_769134600_0001.mp4#t=53.9) · [Recorded input and outcome](../../../Evidence/MatchVillains237/Derived/EarnedHammerAndBook353/Observation.json)

| State | Standard motion | Reduced motion |
| --- | --- | --- |
| Closed cabinet | [Opening](Bell-Closed.webp) | [Opening](Bell-Closed-ReducedMotion.webp) |
| Doors open | [Detached shutters and 10 fragments](Bell-Opened.webp) · [Shutters beyond the cabinet](Bell-Doors-Scattered.webp) | [Shorter shutter movement and 4 fragments](Bell-Opened-ReducedMotion.webp) |
| First charge | [Clapper illuminated](Bell-Clapper.webp) | [Clapper illuminated](Bell-Clapper-ReducedMotion.webp) |
| Second charge | [Lip illuminated](Bell-Lip.webp) | [Lip illuminated](Bell-Lip-ReducedMotion.webp) |
| Third charge | [Upper casting illuminated](Bell-Casting.webp) | [Upper casting illuminated](Bell-Casting-ReducedMotion.webp) |
| Frame breaks | [Four rail sections and 16 small fragments](Bell-Shatter.webp) · [Sections tumbling beyond the cabinet](Bell-Frame-Scattered.webp) | [Four rail sections and four small fragments](Bell-Shatter-ReducedMotion.webp) |
| Bell travels | [Arcing flight](Bell-Flight.webp) | [Shorter arc](Bell-Flight-ReducedMotion.webp) |
| Strike | [Traveling rays](Bell-Discharge.webp) · [Full cross after the edge contact](Bell-Full-Cross.webp) | [Thinner rays](Bell-Discharge-ReducedMotion.webp) · [Full cross after the edge contact](Bell-Full-Cross-ReducedMotion.webp) |
| Goal collection | [Flight to HUD](Bell-Collection.webp) | [Flight to HUD](Bell-Collection-ReducedMotion.webp) |
| Linen Sprout release | [7 torn wrapping pieces](Linen-Release.webp) · [Wrapping beyond the tile](Linen-Scattered.webp) | [3 torn wrapping pieces](Linen-Release-ReducedMotion.webp) |
| Pumpkin release | [Two shell halves, a crown and four chips](Pumpkin-Release.webp) | [Shell halves and crown with shorter travel](Pumpkin-Release-ReducedMotion.webp) |

The level 352 recording shows the row and column tools hitting Pumpkins alongside the hammer cabinets. In Golden Heart the first Pumpkin hit cracks the ornament. On the second hit, the two amber shell halves peel apart and the stemmed crown lifts out as the goal is collected. Standard motion adds four small rind and trim chips, or two per Pumpkin when five or more break in one wave. [Level 352 recorded inputs](../../../Evidence/MatchVillains237/Derived/EarnedRowAndColumn352/Observation.json)

The 27 captures cover both motion settings. At 0.35 seconds after the final standard-motion hit, the editor checks that all four rail sections are still opaque and that their centers have traveled beyond the cabinet. It also checks the Pumpkin breakup, the detached linen and the four arms of the electrical cross. The encoder checks each WebP against the RGB pixels of its full-size Unity PNG. [Packaging check](../package_effects.py)
