# Chapter 7 obstacle effects

Unity 2022.3.62f3 captured the revised effects on GameplayScreen at 720 × 1600 on levels 301 and 305. The recorder checked the eleven Chapter 7 sprite bindings and captured both motion settings. The lossless WebPs preserve the rendered pixels. [Capture times, visible fragment counts and image hashes](Capture.json)

| Board event | Standard motion | Reduced motion |
|---|---|---|
| Level 301. The exposed face stays in its cell while the crown tumbles clear and brass sprays upward. | [Crown hit](Guardian-Crown.webp) · [Brass still airborne after impact](Guardian-Crown-Scattered.webp) | [Crown hit](Guardian-Crown-ReducedMotion.webp) |
| Level 301. Wood splinters and petals fan out as the exposed Guardian flies to its goal. | [Guardian collected](Guardian-Release.webp) · [Scattered splinters](Guardian-Release-Scattered.webp) | [Guardian collected](Guardian-Release-ReducedMotion.webp) |
| Level 305. The case holds the rose jewel and its dial shows one remaining key. | [Case before release](Case-LastKey.webp) | [Case before release](Case-LastKey-ReducedMotion.webp) |
| Level 305. The last complete Rain Key flies to its case. | [Key in flight](Key-Flight.webp) | [Key in flight](Key-Flight-ReducedMotion.webp) |
| Level 305. The lock flashes on contact and ejects brass. The four corners and the glass pane break outward while the jewel flies to its goal. | [Case shatters](Case-Shatter.webp) · [Debris outside the 3 × 3 case](Case-Shatter-Scattered.webp) | [Case shatters](Case-Shatter-ReducedMotion.webp) |

The level 301 capture uses two review Hammers on the same Guardian. The level 305 recorder clears cover through model actions, restores the checkpoint before the final key and delivers that key on the live screen. The assertions check that the crown and chips travel beyond their original cell, that splinters remain visible during Guardian collection and that case debris crosses the edge of the former footprint as the board refills. [Unity recorder](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSevenEffectReview.cs)

The recorded impact frames show 10 crown chips, 13 collection fragments and 32 case fragments in standard motion. Reduced motion shows 4, 5 and 14 respectively. The crown and its chips are still visible 0.36 seconds after contact, after gameplay returns to idle. The case fragments cross the case footprint while the refill is in progress. [Frame counts and checksums](Capture.json)

After the effects revision, Unity verified the Guardian's power and match rules, independent Rain Key footprints and checkpoint restoration. All 50 Chapter 7 levels loaded on their three configured seeds. Winning replays ran through the revised GameplayScreen on levels 301, 305, 330 and 350. [Rule verification](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSevenObstacleVerification.cs)

The level 301 recording shows crowns separating and tumbling away from exposed obstacles around 38 seconds into the referenced segment. The level 305 recording shows the final key docking around 65.9 seconds, the dial flashing and the jewel lifting as the case opens. Golden Heart uses its original carved wood, bronze, glass and rose jewel artwork for those beats. [Level 301 recording](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_e3b105c0-d0a1-4a68-a604-689cc75e707e/Video/MV237_20261206T234053_123560600_0001.mp4#t=37.9,39.1) · [Level 305 recording](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_688b987b-d64e-4f5f-991d-1f3440976746/Video/MV237_20261207T021013_056164400_0001.mp4#t=65.7,67.1)
