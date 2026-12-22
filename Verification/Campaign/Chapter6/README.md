# Chapter 6 · The Garden of Clear Water

Levels 251–300 continue the local campaign from the Chapter 5 Home chest. Select a level in the gallery to compare its opening in Golden Heart’s Unity GameplayScreen with the recorded Match Villains board. Each entry gives the moves, goals and supporting sources. The pre-level previews show how the game presents these objectives before the board opens. [All 50 openings](Gallery.html) · [Capture manifest](CaptureManifest.json) · [Objective previews](Previews/README.md)

## Board reconstruction

The 50 boards contain 4,288 playable cells. Their definitions use the recorded masks, move budgets, objective counts, obstacle anchors, orientations and layers. Later frames establish concealed pieces, vault contents and refill lanes. The first 250 entries keep their existing Unity bindings. [Reference audit](ReferenceAudit.json) · [Levels 251–275](placements251_275.txt) · [Levels 276–300](placements276_300.txt) · [Live campaign catalog](../../../Unity/Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset)

Some labels in the original research ledgers describe an object's appearance. Level 251's tank has the same fish goal and body as level 201. Level 286's similarly labelled objects are sculptures. The per-level notes link the images used to identify those families. The 1,260 visible ordinary tile colors come from the reference frames. Golden Heart supplies its four regular colors for 89 obscured positions. Recorded starter and event grants with unconfirmed provenance are excluded from the fixed opening. [Early source notes](sources251_275.json) · [Late source notes](sources276_300.json) · [Generation receipts](Sources.json)

Level 258 starts with twelve painted cells. Four are visible immediately and eight are under the two right cabinets. A settled frame after both cabinets clear shows the full painted area while the floor objective still reads 66. Across the chapter the evidence audit verifies 162 original images and ten video files, including five pairs of closed and open panel images. [Level 258](Gallery.html#level258) · [Source checks](audit_evidence.py)

The tall vault on level 260, the wide vault on level 270 and the two neighboring vaults on level 295 use the same garden door artwork. Their frames follow the recorded footprints while the locks, hinges and ornaments keep their proportions. The vault review also shows the doors folding apart and the final lock count before reveal. [Level 260](Gallery.html#level260) · [Level 270](Gallery.html#level270) · [Level 295](Gallery.html#level295) · [Vault dimensions and opening animation](../VaultFootprints/README.md)

## Obstacle behavior

| Level | What the footage establishes |
| --- | --- |
| 261 | Three adjacent matches free the one-cell Mummy. Golden Heart's Linen Sprout loses one layer per hit, falls when support clears and counts once when freed. The first-visit card uses the live obstacle artwork. [Three stages and release](Effects/README.md) |
| 264 | Twenty visible sprouts and four more from each of columns 2 and 6 supply a goal of 28. Column numbers start at zero on the left. [Refill witnesses](Gallery.html#level264) |
| 266 | Each of the seven Rainlight cabinets contains four lights of a single color. Ordinary pieces fall diagonally through the corners of touching cabinets. [Board and original footage](Gallery.html#level266) |
| 288 | Clearing foliage reveals the sprout beneath that cell. The three diagonal strips account for all 27 sprouts. [Reveal evidence](Gallery.html#level288) |
| 291 | Clearing eggs opens the four leftmost refill lanes. They supply 8, 10, 10 and 8 sprouts. In the recorded Bomb move, five wrapped pieces fall into the first cleared column before two horizontal reels strike the new arrivals. The other three columns then supply six pieces. [Board and refill footage](Gallery.html#level291) · [Contact and refill comparison](Effects/Parity/README.md) |
| 296 | A Blossom Reel crosses the two missing rows and deposits petals on the nine playable cells along its path. New pieces can enter the lower chamber while reels still block the upper chamber. [Board and recorded moves](Gallery.html#level296) |

Model code owns contact, gravity, release, refill quotas and checkpoint recovery. The renderer reads those events to peel the linen and send the freed sprout to its HUD target. [Linen Sprout rules](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterSixMummyRules.cs) · [Presentation](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/LinenSproutPresentation.cs) · [Imported sprites](../../../Unity/Assets/HeartOfTheRain/Resources/HOTR_ChapterSix) · [Model tests](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixObstacleVerification.cs)

## Native verification

Two visible-board players cleared 44 of 50 levels within the original Match Villains move allowances. They used fresh refill seeds from the local Home attempt path as well as the three configured review seeds. Levels 252, 264, 269, 271, 283 and 291 had no forward-only win in 252 attempts each. Levels 258 and 276 each cleared once in the targeted follow-up. All 44 fresh-seed winning routes are retained with their replay inputs. Human difficulty is unmeasured. [Per-level difficulty and ordinary-play outcomes](PlayerReview/README.md) · [Fresh winning replays](PlayerReview/FreshWins.zip)

Unity 2022.3.62f3 loaded the live catalog and tested the standard opening and both retry seeds for each level. Each opening accepted a first move and restored a serialized checkpoint before and after the move. The level 300 settlement check covered the Chapter 6 finale, the shared Chapter 7 Home and Journey illustration, and a once-only chapter chest. The previous 300 archived routes for levels 151–250 cleared again. [Campaign review code](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixCampaignReview.cs)

All 50 levels cleared in the rendered Unity GameplayScreen on the standard seed. The 50 routes used 732 moves, ranging from 6 to 24 per board. Levels 260, 270 and 295 cleared again with the final vault artwork. The 250 earlier level files and their Unity metadata match the frozen release 417 copy byte for byte. The live catalog binds all 300 level assets in order. [Native results and trace hashes](NativeVerification.json)

All 150 configured routes cleared in the Unity model within their original move budgets, using ordinary swaps and taps. The standard routes took 732 moves. The two retry seeds per level added 1,495, for 2,227 serialized checkpoint restores across the chapter. The search can inspect future refills, so these routes establish reachability. [Standard results](RouteResults.json) · [Standard inputs](StandardReplays.zip) · [Retry results](RetryResults.json) · [Retry inputs](RetryReplays.zip)

The subsequent player pass corrected the level 261 Orb–Rocket interaction. The combined Orb stays at the swipe destination while the vacated lane refills. A five-blue match can now create a second Orb before the converted Rockets launch, as recorded. The source freed eight sprouts. The standard and two retry seeds freed nine, five and four, with different refills and Rocket directions. The three-hit sprout rule and once-only goal credit passed on all three seeds. [Updated comparison and captures](../PlayerPass151_300/Obstacles261/README.md) · [Earlier obstacle review](Effects/Parity/README.md)

## Reproduce the review

Run the Python checks from the project root using the project Python environment.

```powershell
./.venv/Scripts/python Verification/Campaign/Chapter6/author_levels.py --check
./.venv/Scripts/python Verification/Campaign/Chapter4/audit_reference.py --chapter 6 --check
./.venv/Scripts/python Verification/Campaign/Chapter6/audit_evidence.py
```

The PowerShell runner accepts `-Stage Verify`, `Routes`, `Play`, `Openings`, `Effects` and `Regression`. `Play` and `Routes` use the archived standard routes. Use `-Stage Routes -RetrySeeds` to replay the standard and both retry seeds for all 50 levels. Graphics-enabled captures use the actual 720 × 1600 GameplayScreen and store logs, image files and input hashes on E:. [Runner](run_review.ps1)
