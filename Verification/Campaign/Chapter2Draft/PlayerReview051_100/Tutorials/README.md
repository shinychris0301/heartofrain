# Player review of boosters and tutorials, levels 51–100

The stock-selection review used the live Unity campaign catalog, pre-level session and M46 board model. Each level was exercised with all 16 combinations of Rocket, Bomb, Rainbow Orb and Golden Seeker. The graphics review loaded all 50 levels on the real GameplayScreen at 720 × 1600 with Unity 2022.3.62f3 and Direct3D 11.

## Starting boosters

| Levels | What happened before the fix | Player-facing change |
| --- | --- | --- |
| 51 | Five combinations replaced part of the prescribed ordinary Turtle opening with a power-up. | Stock powers use other positions. All 16 selections preserve the ordinary match and its Turtle roll. |
| 52 | All 15 nonempty selections replaced the ordinary Turtle lesson. Its four regular tiles are all needed. | The preview disables the starting boosters, allows normal launch and keeps the stock. |
| 69, 73, 89 | Each board begins without ordinary tiles. The preview accepted a booster and the board then refused to start. | The preview explains that starting boosters are unavailable, disables their controls and allows normal launch. |
| Remaining 45 | All selections launched on the authored opening. | All combinations also launched on both retry seeds. |

Before the fix, 45 of 800 selections failed to start and 20 changed the guided move. After the fix, 180 of 2,400 selections were unavailable at preview across the three seeds. The 2,220 offered selections all launched, including the empty selection on every board. Rejected selections produced empty tickets. The Level 51 and 52 guides retained both ordinary swipe endpoints and a match with an actual Turtle roll. [Pre-fix results](Before.json) · [Fixed results](After.json)

A separate check clicked the actual pre-level modal controls on 51, 52, 69, 73 and 89, for first entry and retry in every supported language. It verified the disabled controls, localized heading, launch button and resulting stock reservation on 50 rendered previews. [Preview click results](Previews.json)

## Obstacle lessons and tool prompts

| First entry | Obstacle | Foreground reading time | Live UI |
| --- | --- | --- | --- |
| 51 | Turtle | 7 seconds | [Screenshot](Introduction51.png) |
| 52 | Turtle | 7 seconds | [Screenshot](Introduction52.png) |
| 61 | Pumpkin | 7 seconds | [Screenshot](Introduction61.png) |
| 70 | Camera | 9 seconds | [Screenshot](Introduction70.png) |
| 71 | Syrup Bottle | 7 seconds | [Screenshot](Introduction71.png) |
| 81 | Knight | 7 seconds | [Screenshot](Introduction81.png) |
| 91 | Sword Rack | 7 seconds | [Screenshot](Introduction91.png) |

All 35 English, Spanish, French, German and Russian cards rendered their localized text and the corresponding live obstacle sprite. The shield intercepted input, the countdown paused under simulated focus loss, and the full Russian reading interval completed once per card. The cards close automatically. No card or blocked Hammer interaction consumed stock or a move. The same launch rules used by HomeLevelFlow suppressed repeat cards on retries, completed levels and previously started attempts across the 50 definitions. On 51 and 52, an off-guide swipe and tool selection were rejected, the guided swipe spent one move and restoring its checkpoint retired the lesson. [Native graphics results](Cards.json)

The reference's Hammer help appears when the player chooses the tool on 64 and 69. In Heart of the Rain, selecting Hammer, Axe or Ram displays its target instruction. Selecting it again clears the prompt. The graphics review checked all three prompts and cancellation on these two boards in all five languages with stock and moves intact. None of the 50 levels requires spending a paid tool to advance a tutorial. [Level 64 reference](../../../../../Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_61_64_FIELD_NOTES.md) · [Level 69 reference](../../../../../Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_66_69_FIELD_NOTES.md)

## Level 70 Camera sequence

The archived first encounter points out the match that creates TNT, the match that lets the Camera cage it and the Winged item that frees it. The live game's generic opening hint previously pointed to a different legal match. The first-encounter Camera card now enables board highlights for the corresponding Bomb and Seeker actions. Each hint checks the current board and drops away when the demonstrated action no longer applies. Players can take another legal move. Ordinary retries and replays use the normal hint setting. [Archived reference and action journal](../../Level070DeviceReview/ReferenceObservation/ReferenceMechanicsEvidence.json) · [Original hint and legal alternatives](CameraReferenceMoves.json)

1. Swipe (2,7) to (3,7). A Bomb forms at (3,7) and receives the Camera warning. [Opening highlight](CameraGuide1.png)
2. Swipe (4,9) to (4,8). The Camera locks the Bomb and marks the new Seeker at (4,7). [Second highlight](CameraGuide2.png)
3. Tap the marked Seeker. It frees the Bomb, which remains on the board. [Seeker highlight](CameraGuide3.png)

Coordinates are zero-based from the bottom left. The review used the same native Unity swap and tap handlers called after gesture recognition for this sequence. Background timing used the HUD's editor foreground override. Retry and history conditions were exercised through the launch planner. Device taps, durable-profile settlement and full-attempt difficulty are covered separately by the campaign review.

To repeat the native checks, run `Run.ps1 After` for the three-seed matrix, `Run.ps1 Cards` for the graphical gameplay review and `Run.ps1 Previews` for the preview controls. The runner stages each editor helper temporarily in the canonical Unity project and writes its Unity log under E:/HOTR_BuildTemp.
