# Chapter 5 mechanic review

These observations were recorded during preparation of the standalone Spring Reservoir prototype. Later footage established both capsule hits, the fish bag and collection hits, and the second Rocket contact on a raised trap. [Recorded interactions](Effects/SourceInteractions.json) · [Campaign implementation](README.md) · [Original prototype](Level201/README.md)

The 50 supplied opening images for levels 201–250 match their recorded SHA-256 hashes. Golden Heart’s Chapter 5 title is *Bread for Every Table*. Home, Journey and the Chapter 4 finale share its illustration. [Reference field notes](../../../Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_201_300_FIELD_NOTES.md) · [Golden Heart illustration](../../../Unity/Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter005.jpg)

| Mechanic | Observed behavior | Open questions at prototype review |
| --- | --- | --- |
| Multi-stage reservoir, level 201 | The tutorial calls for four adjacent matches. The playthrough shows a reservoir breaking into two capsules, followed by loose fish and collection. The objective stays at 20 in the recorded break frame. | Capsule hit stages, placement when cells are occupied, and which subsequent contacts collect the fish. |
| Power-capturing flower, level 231 | Adjacent matches damage the flower. The guided sequence shows a power-up being captured and then freed when the flower is removed. | Capture range and priority when several powers qualify, remaining durability after capture, and release ordering during a cascade. |
| Power-triggered trap, level 235 | A Rocket raises the flat traps in its path while the objective count stays at 36. A later adjacent match leaves the raised traps and counter intact. | The clearing contact, retriggering, and repeated hits during the same power chain. |

[Reservoir introduction](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_45f93634-b7af-4dd5-ad2b-85c68b46d9a0/Screens/20261202T003908_618737500_L201_A1_AcknowledgePufferFishIntro_before.png) · [Reservoir break frame](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_45f93634-b7af-4dd5-ad2b-85c68b46d9a0/Screens/20261202T004017_603562600_Continuous_L201_A1_G0_2_after_0.png) · [Flower sequence](../../Evidence/MatchVillains237/Setup/HungryFlower231/Observation.json) · [Trap sequence](../../Evidence/MatchVillains237/Setup/SpikeTrap235/Observation.json)

The existing Launcher code provides multi-cell ownership and timed emissions. The Watch Lantern already supplies a model-driven example of a visible held-power state. Those are integration points for an original Golden Heart treatment. A separate obstacle family can carry a reservoir's intermediate pieces and collection state through checkpoints. [Launcher and emission model](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeObstacles.cs) · [Watch Lantern model](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourObstacles.cs)

The Chapter 4 verification now checks levels 151–200 and tests the transition to level 201 both with and without a playable next chapter. Unity 2022.3.62f3 passed the 50-level Chapter 4 regression. [Verification source](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourReview.cs)
