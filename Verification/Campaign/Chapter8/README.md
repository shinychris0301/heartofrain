# Chapter 8 · The Bridge of Neighborly Hands

Levels 351-400 use the recorded Match Villains opening masks, obstacle coordinates, shared footprints, move limits and HUD goal counts. Unity resolved 4,165 playable cells, including 2,098 obstacle pieces covering 3,032 cells and ten exposed key or floor cells. All 236 comparisons of obstacle, reserve and layer counts match. [Board geometry](BoardGeometry.csv) | [Obstacle counts](ObstacleCounts.csv) | [Native opening audit](ReferenceAudit.json)

The gallery pairs each 720 by 1600 Golden Heart GameplayScreen opening with the recorded frame used to map it. The unboosted boards preserve the four regular colors. There are 1,049 classified regular tiles. Pre-delivery footage provides another seven colors on level 357. The remaining 67 cells where entry powers or deliveries obscured the base board use a deterministic regular tile. [All 50 paired openings](Gallery.html) | [Capture hashes and source frames](CaptureManifest.json)

## Obstacles

The Storm Bell appears on 25 levels. There are 68 cabinets visible at entry and four more behind the two Color Vaults on level 360. Its four cells share five charge stages. The first power hit opens the painted shutters, the next three charge the bell, and the fifth releases it to strike a distant row and column. The strike can trigger Rockets and other bells. A Hammer can advance it without spending a move. The original game's target-selection formula remains unknown. [Obstacle study and recorded interactions](ObstacleStudy.md)

On the fifth hit, the Storm Bell housing separates into four riveted rail sections. A broken Pumpkin sheds two amber shell halves and a crown. Blossom Reels scatter petals across the tiles in their lane. Rain Coils show a Volt forming at the nozzle and the tile it replaces contracting on arrival. Reservoirs and capsules launch their two payloads from distinct points on the source. The gallery pairs the same campaign move in standard and reduced motion. [Gameplay motion gallery](Motion/Gallery.html) | [Bell and Pumpkin impact stills](../StormBellStudy/Effects/README.md) | [Color Vault captures](Effects/README.md)

Level 370 releases 18 Knights, 17 Coins and one Rain Coil from its four-color door. On level 395 the three Rose Jewel Cases conceal 27 Crowned Guardians, and the two Color Vaults hold 30 Coins. The Rain Key footprints follow the recorded flights. Some level 355 assignments use simultaneous dial changes. The per-column division of future Linen Sprouts on level 354 and Knights on level 381 is inferred from observed entrances and total supply. [Key footage](KeyFootage.json) | [Door phases and payloads](reference_vaults.py) | [Concealed layers and refills](reference_layers.py)

## Verification

Unity 2022.3.62f3 verified the standard and two retry openings for all 50 levels, accepted a first input on each, and restored 150 checkpoints across the three earlier Chapter 8 revisions. Native tests exercised all eight Color Vault phase boundaries across levels 360 and 370 and checked the exact contents at release. The earlier 350 level definitions and their metadata retain all 700 baseline checksums. [Native review](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightCampaignReview.cs) | [Vault and Storm Bell regressions](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightObstacleReview.cs)

The independent reference audit reads saved Unity snapshots and the separately recorded opening ledgers. It checks every obstacle cell, the shared pieces' full footprints, the linked Frost walls, case dials, classified colors and HUD goals. Endpoint crops confirm the orientation of all 40 Emerald grinders and 21 Blossom Reel bases. [Reproducible audit](review_reference.py) | [Snapshot archive](NativeOpeningSnapshots.zip)

All 150 standard and retry routes cleared in the Unity board model within the recorded move limits. They used 2,186 ordinary swaps and taps, with a checkpoint restored after every action. The search could inspect future refills. [Route results](RouteResults.json) | [Winning inputs](WinningReplays.zip)

Each standard route also cleared through the live GameplayScreen. The 50 clears took 719 swaps and taps. Level 400 finished in 14 of its 16 moves. [Rendered playthrough results](PlayVerification.json)

After the effects revision, Unity replayed the five filmed boards through to a win. Levels 351, 352, 356, 364 and 387 used 7/35, 13/17, 11/21, 12/16 and 19/28 moves respectively. The 12 normal-speed clips contain 496 consecutive GameplayScreen frames across six standard and reduced-motion pairs. Rendering was verified in the Unity Editor. [Motion gallery](Motion/Gallery.html) | [Timing and route fingerprints](Motion/Capture.json)

A separate automated player chose moves from the visible board on eight fresh seeds per level. It won 17 of 400 attempts across eight levels and recorded zero engine faults. The verified routes establish reachability. Human difficulty and performance on an Android device remain unmeasured for this revision. [Per-attempt results and level hashes](ForwardPlayer.json)

A file-backed profile at the former level-350 cap opened the Chapter 8 story, claimed the Chapter 7 chest and started the current level 351. A second profile settled level 400, opened the Chapter 9 story and received the Chapter 8 chest once. [Campaign boundary screens and receipt](Frontier/README.md)

## Reproduce the review

Run from the project root. Unity review output goes to `.verification-cache/Chapter8` on E:. The openings and replay stages use the graphics-enabled Unity 2022.3.62f3 editor.

```powershell
./.venv/Scripts/python -B Verification/Campaign/Chapter8/author_levels.py --check
./.venv/Scripts/python -B Verification/Campaign/Chapter8/bind_catalog.py --check
./.venv/Scripts/python -B Verification/Campaign/Chapter8/level_reports.py --check
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Verify
./.venv/Scripts/python -B Verification/Campaign/Chapter8/review_reference.py --publish-from .verification-cache/Chapter8/Verify
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Routes -RetrySeeds
./.venv/Scripts/python -B Verification/Campaign/Chapter8/publish_review.py prepare
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Openings
./.venv/Scripts/python -B Verification/Campaign/Chapter8/opening_gallery.py
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Replay
./.venv/Scripts/python -B Verification/Campaign/Chapter8/publish_review.py publish
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Player
./.venv/Scripts/python -B Verification/Campaign/Chapter8/publish_review.py publish-player
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Frontier
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Generators
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Reservoir
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Motion
./.venv/Scripts/python -B Verification/Campaign/Chapter8/package_motion.py
```
