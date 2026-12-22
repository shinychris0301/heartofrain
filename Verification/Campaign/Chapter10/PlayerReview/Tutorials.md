# Tutorials and tools · Levels 451–500

**Level 451 has the only new in-board lesson.** It introduces the Hen, using the same coop, bird and Golden Egg as the board. The [supplied lesson](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials/Level451.json) and the [Unity opening](../Openings/Level451.png) both start with 30 moves and a goal of 50 Golden Eggs. Matching next to a hen collects an egg. The local card also explains that the hens change nests after each move.

No forced booster lesson or guided swap appeared in the first-visit plans for these 50 boards. The live and catalog planners agreed, and retries, previously started attempts and completed levels suppressed the introduction. No defect in the lesson or the targeted controls required a runtime change.

## What players see

[English](Tutorials/Tutorial451-en.png) · [Spanish](Tutorials/Tutorial451-es.png) · [French](Tutorials/Tutorial451-fr.png) · [German](Tutorials/Tutorial451-de.png) · [Russian](Tutorials/Tutorial451-ru.png)

The five captures show the complete instruction and illustration. The Editor kept one Russian gameplay screen open and switched the card language for each sample. Spanish used reduced motion. The Russian sample stayed fully visible for 7.01 seconds, then closed once. The harness closed the other four after capture. Atlas presses while any card was open had no effect on stock or board state.

After the introduction, an idle hint on 451 identified a legal swap. Selecting a tool hid the hint. The [Hammer](Tutorials/Level451-Hammer.png), [Axe](Tutorials/Level451-Axe.png) and [Ram](Tutorials/Level451-Ram.png) showed the correct target type in all five languages. Selecting the same tool again cancelled 12 prompts. Pausing cancelled the other three. All returned control with unchanged stock and board state.

The Hammer rejected an empty coop in all five languages. A Hammer on a hen collected one egg, leaving 49 on the counter and all 30 moves. The Axe and Ram hit pins on 455 and Atlas shuffled movable pieces on 464. Each accepted use spent one owned item. Repeating the debit after reopening the local test profile preserved the original charge. When stock was empty the game requested an offer without moving pieces or spending another item. These tests did not make purchases.

## Recorded interactions

The [supplied timeline](../../../Evidence/MatchVillains237/Derived/Campaign401_500/BoosterTimelines.html) shows four tools. Golden Heart keeps its [established controls](../../../../Codex_Handoff/Documentation/04_GAMEPLAY_AND_LEVEL_SPEC.md). Its Axe hits a column and the Ram hits a row. The comparison follows the selected lane and the affected piece. The board tests reached the targets from ordinary winning route prefixes. Their refill state, moves remaining and secondary cascades can differ from the recordings.

| Source example | Golden Heart result |
|---|---|
| [453 · Cannon](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level453_ToolFrames.jpg) | The Axe swept the left column and collected four direct eggs. The reference counter dropped by eight across the full sequence including cascades. |
| [455 · Hammer](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level455_ToolFrames.jpg) | After two extra setup hits, the final Hammer broke the exposed lower bottle and extended the covered floor. |
| [460 · Axe](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level460_ToolFrames.jpg) | The Ram crossed the same row of three revealed hens, collecting three direct eggs. |
| [464 · Magic Book](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level464_ToolFrames.jpg) | The Atlas shuffled the movable pieces and left both Coils in place. |
| [476 · Magic Book](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Checkpoints/L476_A3.json) | The recording shows a shuffle and cascades that spread syrup to four cells. [Atlas](../../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterRulesPure.cs) chooses a legal arrangement without an immediate match. The local checks preserved the counters across all three seeds. |
| [495 · four tools](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Checkpoints/L495_A2.json) | Ram cracked four ice faces. Axe hit two in the right column. Hammer left the corner face with one layer. Eight faces remained on the goal counter. Atlas then preserved the fixed pieces. This covered the same targets on three openings, with different surrounding pieces from the source TNT chain. |

Every tested action spent one item and zero moves. The first four comparisons ran in the Unity Editor board model. The [476 and 495 probe](Tutorials/ToolExamples.json) ran 15 tool uses with the Unity-compiled assembly under .NET. It checked the checkpoint after each use. These are separate from the [screen checks](Tutorials/Receipt.json). Golden Heart activates a stocked Atlas immediately. The reference Magic Book asks for confirmation.

The source also shows six Home activation notices. The visible level buttons behind Super Thunderball read [455](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225411_437560700_L454A3AcknowledgeSuperThunderball_before.png), [465](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1ff14c38-b298-46f4-9d3f-d76a8f29fb63/Screens/20261210T021824_817865400_Continuous_L464_AcknowledgeSuperThunderball_before.png) and [478](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_f7357fd3-d9dd-475d-bed3-ad131395f37b/Screens/20261210T101438_037341600_Continuous_L478_RestoreAndroidFullscreen_after.png). Those behind Super Snitch read [475](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_bb666bd0-72d7-4431-bc45-1e2ea799457d/Screens/20261210T032029_266003700_Continuous_L474_AcknowledgeSuperSnitch_before.png), [482](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_06c4e6ee-2c18-466a-86a8-8852f8b59e6c/Screens/20261210T105018_031622100_Continuous_L482_OpenPrelevel_after.png) and [497](../../../../Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fd0e98c5-49ed-40a2-bfe8-00977afbab8f/Screens/20261210T145547_206889700_Continuous_L496_AcknowledgeSuperSnitch_before.png). These notices do not teach a board gesture. This review covers gameplay guidance and local stock.

## Starter coverage

The [shared Editor checks](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerTutorialReview401To450.cs) tested 16 possible starting-item selections on all 50 levels with three opening seeds each. All 2,400 combinations started. The checks followed 135 opening sequences involving Snap Bloom captures and confirmed the selected powers were created before capture. In 36 Atlas tests on the six Blueprint boards, protected cells stayed fixed. Denied debits left the same checkpoint and stock.

The [Chapter 10 checks](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/PlayerTutorialReview451To500.cs) verified 48 level 500 openings with all 34 scripted powers intact. After checkpoint restore and the opening explosion, any selected starting powers arrived in the center columns exactly once. The supplied run used no starting items, so the deferred delivery is a local design choice.

## Reproduce

Run from the project root on E with Unity closed. The screen checks use Unity 2022.3.62f3 at 720 × 1600. They call the live tool selection and gesture handlers. The separate managed checks render no frames.

```powershell
$review = 'Verification/Campaign/Chapter10/PlayerReview'
foreach ($name in 'run_tutorials','run_tool_examples') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/$name.ps1"
    if ($LASTEXITCODE) { throw "Tool review failed in $name" }
}
./.venv/Scripts/python -B "$review/publish_tutorials.py"
```
