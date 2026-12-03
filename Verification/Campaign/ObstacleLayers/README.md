# Obstacle removal order across levels 1–150

Build 380 includes the top-first damage rule introduced in build 379 and fixes the animation on exposed mud. On level 143, column 1, row 6 from the top, one Hammer used to remove both the Knight and its mud. On the repaired board, the first Hammer removes the Knight and exposes the mud. A later hit can remove the mud, including after saving and restoring the board. [Signed build](../Release380/Build.json) · [Native reproduction and tests](../Chapter3/PlayerReview/LayerOrderChecks.cs)

On signed Android build 380, the first Hammer changed the Knight goal from 27 to 26 while mud stayed at 27. The second Hammer changed mud to 26 while the Knight count stayed at 26. The move counter stayed at 19 throughout. [Compare the three Android screens](Android/L143-Hammers.jpg) · [Device gestures and counters](Android/Stages/L143.json) · [Native checkpoint test](KnightOverMud143.json)

A second issue appeared on level 34, column 4, row 10. After the fifth Hammer removed a cabinet, the target cell contained only mud. The sixth Hammer was a valid hit, but the impact renderer required an occupant in the previous board snapshot. It threw an exception and the app released the attempt. The renderer now uses the contact coordinates for this case, including Axe and Ram strokes across empty mud. The native regression samples all three impact animations. The signed build input comparison found that this renderer was the only asset change between 379 and 380. [Original signed fault](Android/Build379/BareMudFault.json) · [Corrected impact renderer](../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterTimelinePure.cs) · [Build comparison](BuildComparison.json)

On the corrected signed build, level 34 showed 24 mud cells both before the first Hammer and after the fifth. The sixth changed the counter to 23, left the same attempt active with 26 moves, and reduced the Hammer stock from 25 to 24. [Compare the Android screens](Android/L034-Hammers.jpg) · [Six actual touches and the saved attempt state](Android/Stages/L034.json)

The power and booster code previously damaged the occupant, looked up the now-empty cell and cleared the mud during the same contact. The live board now remembers which obstacle covered each cell when a match, power wave, tool stroke or fired pod began. Every part of that impact sees the same top layer, including different cells of a shared cabinet. A later independent hit in a cascade sees the newly exposed layer. A closing hit on a safe or vault follows the same rule for its contents. The board records ordinary goal changes only when the corresponding layer is actually collected. [Surface lookup](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/ObstacleLayers.cs) · [Board resolution](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [Booster strokes](../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterRulesPure.cs) · [Launcher pods](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeObstacles.cs)

## Campaign coverage

The native Unity 2022.3.62f3 survey constructed all 150 shipped boards. Twenty-seven contain fixed mud. Twenty-five start with another obstacle over at least one mud cell. Across those levels there are 827 covered cells under crates, Knights, Pumpkins, spirit boxes, cabinets, cameras, sword racks, Emerald bars, flowers and Seed Launchers. The survey exercised 1,117 accepted Hammer, Axe and Ram strokes. Each Hammer targeted an occupied mud cell. A row or column stroke could strike several cells of one cover. The audit also tested a vertical Rocket on level 143. [Results for all 150 levels](AllLevels.json)

| Chapter | Levels with an obstacle over mud at the start | Covered mud cells |
| --- | --- | ---: |
| 1 | 33, 34, 39, 40, 47 | 187 |
| 2 | 60, 63, 67, 70, 77, 89, 90, 93, 97, 100 | 326 |
| 3 | 108, 117, 120, 122, 126, 127, 130, 135, 143, 148 | 314 |

The bound Cameras on levels 100 and 120 require an on-board power hit. I targeted each directly with the on-screen Hammer. Both attempts stayed active, both retained all 30 Hammers, and both mud counters held steady. [Level 100 input](Android/Stages/L100.json) · [Level 120 input](Android/Stages/L120.json)

The survey opened all 11 authored safe and vault footprints, tried the same contact against a newly revealed coin, and then collected the coin with a fresh Hammer after a checkpoint restore. It tested all 52 foliage-covered Pumpkins on level 69 and all 83 armored Emerald bars. A hit that exposes a Pumpkin preserves its two starting hit points. A hit on an Emerald sleeve advances the sleeve and preserves the length of the bar. [Native tests](../Chapter3/PlayerReview/LayerOrderChecks.cs)

All 150 levels have a verified clear under the final rules. Of the earlier recorded routes, 140 still cleared with their existing gestures. The other ten needed a revised sequence. The chapter-three routes use 658 moves across all 50 stages. Each verification restored a checkpoint between board moves. [Exact routes and move counts](Clears.json) · [Chapter 3 openings and winning paths](../Chapter3/Gallery.html) · [Player difficulty for levels 101–150](../Chapter3/PlayerReview/Difficulty.md)

The 1,136 gestures selected for the player review also remained legal on the updated boards. Six stages cleared and 44 ran out of moves. Six attempts finished with additional mud, on levels 122, 126, 130, 135, 143 and 148. On level 130 I finished all the obstacles above the mud and still needed three mud cells. [Final player journal](Personal379.json) · [50 settled player screens and 50 rendered winning runs](RenderedGameplay.json)

## Signed Android results

Build 380 received 98 Hammer target taps across the 25 affected stages. Ninety-six spent a Hammer, and the two bound Cameras retained the tool. On 21 stages I saw the cover disappear and a later Hammer clear its mud. On the other four, two spirit boxes released spirits while standing over mud, and the two Cameras rejected the Hammer. The 89 captured mud counters matched the expected values on all 25 boards. [Inputs and screenshots for each stage](Android/Summary.json) · [Visible counter readings](Android/MudHUD.json)

On level 130 I targeted the Seed Launcher separately to cover the tenth obstacle type. Its fourth hit fired the pods and exposed the mud under the selected cell. Another cell cleared during the discharge. The fifth Hammer cleared the selected mud, with all 19 board moves still available. All ten cover types received actual Android input. [Seed Launcher screenshots](Android/L130-Hammers.jpg) · [Results by cover type](Android/CoverFamilies.json)

Three ordinary winning routes also removed all ten bound Cameras on levels 100, 120 and 130. Their 40 mud cells remained visible after the power hit that removed each Camera footprint and cleared later in the route. [Power and mud results](CameraPowerClears.json) · [Camera replay test](CameraLayerReplay.cs)

I then played all 19 moves of a fresh level 143 attempt directly from the Android screen. I created an Orb and combined board powers, used no inventory boosters, exhausted the move budget and declined Continue. The app deducted one life and returned to the level 143 retry preview. Both QA profile slots were restored to the original bytes after testing. The 252 emulator samples each recorded the same single running instance. [Hand-selected moves and result](Android/HandsOn143.json) · [Retry screen](Android/Images/L143-HandsOn-RetryPreview.webp) · [Session and restoration](Android/Session.json)

The signed APK retained the release certificate and both save slots during the update. Its packaged catalog contains 150 level bindings, 461 texture resources and 41 audio bindings. [Upgrade receipt](Android/Upgrade.json) · [Level bindings](../Release380/PackagedLevels.json) · [Artwork](../Release380/PackagedArtwork.json) · [Audio](../Release380/PackagedAudio.json)

The signed test enters each affected stage from Home, waits for the Hammer targeting overlay and checks the resulting inventory and active attempt. Its comparison board replays the same seed in Unity. The screenshot reader identifies the white numerals on the mud goal independently from the comparison board. [Android input driver](check_android.py) · [Same-seed Unity board](LayerDeviceCases.cs) · [Read the visible mud counter](read_mud_hud.py)
