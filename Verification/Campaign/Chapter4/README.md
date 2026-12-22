# Chapter 4 · The First Clear Flow

Levels 151–200 follow the photographed Match Villains boards. The 50 openings contain 4,311 playable cells in total. Individual boards range from 69 to 99 cells and from 16 to 40 moves. The gallery pairs each opening from Golden Heart’s Unity GameplayScreen with the source photograph, move budget, objectives and evidence for any concealed layers. [Side-by-side opening gallery](Gallery.html) · [Per-level source audit](ReferenceAudit.json)

One LDPlayer guest completed a normal-speed unboosted attempt on every Chapter 4 level using the approved Watch Lantern build. The report includes all 50 device openings, each level’s difficulty, the six guided gestures, and the separate Unity obstacle and route checks. [Full player playtest](FullPlaytest/README.md) · [Difficulty for levels 151–200](FullPlaytest/Difficulty.md)

The current redesign covers the Frost Trellis glass and stages, the Blossom Reel winding and discharge, and the Watch Lantern capture and fall. It also improves Launcher departure timing, Camera restraints, and impact fragments. [Redesign notes and motion captures](ObstacleRedesign/README.md)

The latest obstacle pass brings Golden Heart’s painted glass, carved wood, and warm bronze into the Frost Trellis, Blossom Reel, and Watch Lantern. The individual reviews show the art at board scale and in motion. [Painted obstacle review](PaintedObstacles.md) · [Frost Trellis](FrostTrellis/README.md) · [Blossom Reel](BlossomReel/README.md) · [Watch Lantern](WatchLantern/README.md)

The Frost Trellis follow-up sharpened the pane joints and damage marks and kept the cracked panes lit in the healing lesson. The corrected build ran all 19 Frost stages on one LDPlayer guest, and the Unity GameplayScreen cleared all 19 standard-seed routes. [Android comparison](FrostTrellis/Android/Clarity.webp) · [Frost playtest](FrostTrellis/Playtest.md)

## Gameplay

| First level | Golden Heart obstacle | Recorded interaction |
| --- | --- | --- |
| 161 | Frost Trellis | Individual panes keep their own cracks. A missed move heals one stage. Distinct impacts can deepen a crack within one move, and a fully broken pane shatters its connected wall. |
| 181 | Blossom Reel | The head retracts toward its base. On release the reel hits obstacles and lays petals along its lane. The HUD starts at zero and tracks the petals on the board. A permanent Rain Coil can receive a hit as the sweep passes. |
| 185 | Watch Lantern | Drop a lantern through its column exit. A lit lantern holds an immediately adjacent power in its row. A direct hit frees the power, and the lantern can relight after the next paid move. |

Level 169’s lower opening Bomb breaks an 85-cell ice sheet. The reveal preserves all 15 eggs, 15 pumpkins, 44 Knights and 44 soil cells. On level 182 the first guided swap releases three reels, breaks 12 crates and leaves 24 petals. On level 190 the last Locker jewel releases the whole bank so the three lanterns can descend. Model events drive these changes and their impact effects. [Obstacle model](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourObstacles.cs) · [Connected ice and concealed contents](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourFrostWalls.cs) · [Locker behavior](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeObstacles.cs)

## Reconstruction

The generator reads the original Android opening ledgers, checks the photographs, and converts the top-down source coordinates into Unity board coordinates. The two placement files identify obstacle anchors, orientation, full footprints and ice boundaries. Additional witnesses pin tutorial frames, chest contents, and before-and-after reveals. The existing Chapter 4 titles, level GUIDs and four regular tile colors are retained. [Generator](author_levels.py) · [Levels 151–175](placements151_175.txt) · [Levels 176–200](placements176_200.txt) · [Source photographs](Sources.json)

The independent audit compares the serialized definitions with their reviewed coordinates, layer contents, move budgets, goals and source hashes. It covers 82 separate frost walls occupying 539 cells, as well as 64 directed Blossom Reels occupying 314 cells. The source does not expose every initial regular tile. The unboosted boards use deterministic regular colors in 67 obscured positions, including positions occupied by temporary entry rewards in the recordings. [Audit](audit_reference.py) · [Early-level qualifications](sources151_175.json) · [Late-level qualifications](sources176_200.json)

Some concealed details remain inferred. These include the per-column Knight reserves on levels 151 and 172 and parts of the soil placement on levels 154, 167, 174, 178 and 193. The gallery identifies the affected boards and links the evidence for each decision.

## Unity verification

Unity 2022.3.62f3 loaded all 50 levels from the campaign catalog, checked their openings on the standard seed and both retry seeds, and restored checkpoints before and after the first legal move. The native regression suite also exercises obstacle encounters, source-driven opening moves, refill lanes, Chapter 4 completion and its Home reward. [Catalog and interaction checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourReview.cs) · [Obstacle regression tests](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourObstacleVerification.cs)

The native route runner cleared all 150 configured openings in 4–25 moves, restoring 1,986 checkpoints. The 50 standard-seed replays also cleared through the rendered GameplayScreen. The follow-up review separately sampled 150 unboosted attempts using the current board at each move, resulting in 21 clears and 129 normal move-limit losses. [Per-seed results](RouteResults.json) · [Capture manifest](CaptureManifest.json) · [Difficulty by level](PlayerReview/Difficulty.md)

The follow-up captures show frost facets, the Blossom Reel’s recoil and petal wave, the Lantern’s catch and release, and the Volt and Seed Launcher landing effects. A pixel check confirms that all 24 petal beds from the level 182 opening move are visible. [Obstacle analysis, native captures and tutorial results](PlayerReview/README.md)

Levels 161 and 182 preserve their teaching moves when a player brings starting boosters. Level 161 places the selected boosters after its second lesson move. Level 182 places them after the first reel discharge. The pending grant survives a checkpoint restore, and level 169 blocks reservations while its opening has no ordinary tiles. [Native verification receipt](NativeVerification.json) · [Starting booster model](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/StartingPowersPure.cs)

The published Android build 402 contains levels 1–150. The isolated Chapter 4 QA package exercised level 200 through its first clear, finale, Home reward, and relaunch on one LDPlayer guest. It also checked the new obstacle encounters on levels 169, 182, and 185. [Android integration results](AndroidIntegration/README.md) · [Earlier Android and player review](PlayerReview/README.md)

Run `author_levels.py --check` and `audit_reference.py --check` with the project Python environment to recheck the published definitions and source receipts. The gallery accepts captures with matching definition hashes and a native Unity log. [Capture manifest](CaptureManifest.json) · [Gallery publisher](gallery.py)
