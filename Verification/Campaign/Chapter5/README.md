# Chapter 5 · Bread for Every Table

Levels 201–250 are bound in the campaign catalog. The gallery pairs the opening of each level in Golden Heart’s Unity GameplayScreen with the recorded Match Villains board. It includes the move budget, objectives and sources for concealed cells. [Opening gallery](Gallery.html) · [Per-level source audit](ReferenceAudit.json)

The three new obstacles use the garden’s established stone, glass, enamel, bronze and painted foliage. The 4 December playtest corrected falling fish capsules, staged fish collection, Snap Bloom capture and release, and the lid debris from a Briar Plate’s first hit. [Current playtest and visual evidence](../Levels151_250Playtest/README.md) · [Earlier comparison that identified the discrepancies](ParityReview/README.md)

## What the player encounters

| First level | Obstacle | Interaction |
| --- | --- | --- |
| 201 | Spring Reservoir | Four contacts break the 2×2 reservoir and throw two sealed capsules. A capsule can fall intact when its support clears. Its first hit throws off the lid and exposes two fish. Its second releases both in glass vessels. A fish swells inside its vessel on the first hit. The second frees the fish and counts it once. |
| 231 | Snap Bloom | Matching beside a bloom removes its leafy protection. Its head reaches into a neighboring cell to take a power that forms or settles there, including a chest delivery. Removing the flower returns the same kind of power to the board, still at full size when it lands. The emptied socket stays blocked until the last flower in its bordered bed clears. |
| 235 | Briar Plate | Regular tiles can occupy flat plates. The opening Rocket scatters the lid at its starting cell and raises nine sets of thorns as it travels, leaving the target at 36. Adjacent matches leave raised thorns in place. A subsequent Rocket through the raised thorns clears them. |

The current visual review follows a sealed capsule, its fish, a flower catch and release, and both hits on a plate. [Obstacle playtest](../Levels151_250Playtest/README.md) · [Original footage and source timestamps](Effects/SourceInteractions.json)

Level 201 opens with five reservoirs on 76 cells, 30 moves and a goal of 20 fish. The older two-reservoir board is retained as an editor fixture for the original artwork and animation. Level 250 opens with two independently locked vaults. Their color phases uncover a Seed Launcher, 35 coins and 24 Briar Plates. Clearing the level leads through the Chapter 5 finale to the Home chest. Journey and Home share the existing Chapter 6 garden illustration. [Level 201](Gallery.html#level201) · [Level 250](Gallery.html#level250) · [Historical reservoir prototype](Level201/README.md)

## Reconstruction

The authoring files use row and column coordinates measured from the top left of each recorded board. The generator converts them to Unity coordinates and checks the original photograph hash before building each definition. The separate audit checks the 50 serialized definitions against the masks, oriented footprints, layer placements, moves and HUD goals. Across the 4,162 playable cells, the source exposed the colors of 1,222 ordinary opening tiles. The generator fills 97 obscured ordinary positions with the four established colors. [Levels 201–225](placements201_225.txt) · [Levels 226–250](placements226_250.txt) · [Authored definitions](../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels) · [Generation receipts](Sources.json)

Later reveals account for all 59 soil cells on level 220 and all 34 on level 239. On levels 213, 221 and 247 the source establishes which columns supply extra Knights or pumpkins and how many must enter in total. The levels divide each supply equally among those columns. The exact split remains unconfirmed. Recorded Rocket, Bomb and flying-power hits establish the capsule and fish stages. The exact landing algorithm, flower priority with competing powers and outcomes of some tool combinations also remain unconfirmed. [Early-board notes](sources201_225.json) · [Late-board notes](sources226_250.json) · [Recorded obstacle interactions](Effects/SourceInteractions.json)

## Implementation files

- The M48 board asset binds the 50 level definitions in order. The progression limit is 250. [Campaign bindings](../../../Unity/Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset) · [Progression](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/CampaignProgression.cs)
- The M46 board model owns obstacle damage, capture, release, checkpoint state and finite refill supplies. The M48 partials implement the Chapter 5 rules. [Board model](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [Reservoir](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/SpringReservoirRules.cs) · [Blooms and plates](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFiveGardenRules.cs) · [Vault payloads](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTwoReferenceVaultPure.cs)
- The presentation reads model events to draw the animated obstacle stages. The GameplayScreen guides the introductory bloom and plate swipes. [Art and animation bindings](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFivePresentation.cs) · [Imported sprites](../../../Unity/Assets/HeartOfTheRain/Resources/HOTR_ChapterFive) · [Teaching swipes](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GardenMatchLesson.cs)

## Verification

The Unity 2022.3.62f3 campaign check opens each standard and retry seed, submits a legal move, and restores the board before and after that move. It also checks the recorded flower and trap tutorial inputs with selected boosters and the level 250 first-clear reward. The gallery publisher accepts only 720 × 1600 GameplayScreen images whose definition and native log hashes match. [Verification source](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFiveCampaignReview.cs) · [Capture manifest](CaptureManifest.json)

All 50 standard-seed routes cleared in the rendered Unity GameplayScreen, using 724 moves in total and 9 to 26 moves per level. Each turn survived a serialized checkpoint restore. All four plate boards and all ten flower boards cleared again after their final animation corrections. Level 241 takes 18 of 19 moves on the standard seed and 19 on each retry. All 150 Chapter 5 standard and retry routes cleared in the model. The same runtime reproduced the original moves and fingerprints for all 150 archived Chapter 4 routes and their 1,986 checkpoint restores. [Current native verification](NativeVerification.json) · [Per-level standard results](RouteResults.json) · [All-seed difficulty and first-visit checks](../Levels151_250Playtest/Difficulty.md)

The earlier Android smoke run opened levels 201, 231, 235 and 250. The follow-up playtest exercises the corrected obstacles, Home rewards and cold launches in a separate Android QA build. [Final obstacle checks on Android](../Levels151_250Playtest/Android/GardenCorrection/README.md) · [Eleven-level Android playtest](../Levels151_250Playtest/Android/README.md) · [Earlier Android screenshots](Android/README.md)

Run `author_levels.py --check` here and `../Chapter4/audit_reference.py --chapter 5 --check` using the project Python environment. The PowerShell runner accepts `-Stage Verify`, `-Stage Openings`, `-Stage Routes`, `-Stage Play` and `-Stage Regression`. It writes native evidence under `E:/HOTR_BuildTemp/Chapter5Campaign`. [Runner](run_review.ps1)
