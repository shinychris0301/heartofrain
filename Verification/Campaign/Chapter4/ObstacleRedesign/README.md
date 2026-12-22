# Chapter 4 obstacle redesign

The component reviews have the current artwork and motion. The captures below document the earlier pass. [Frost Trellis](../FrostTrellis/README.md) · [Blossom Reel](../BlossomReel/README.md) · [Watch Lantern](../WatchLantern/README.md)

The recorded actions establish which part of each obstacle changes during a hit, release, or recovery. Golden Heart uses carved wood, beveled brass, painted flowers, and rain glass across the three new obstacles. The level definitions still provide each cell, goal, and move budget used by the native review. [Opening gallery](../Gallery.html) · [Definition and source audit](../ReferenceAudit.json)

| Obstacle | What the player sees |
| --- | --- |
| Frost Trellis | A joined brass frame surrounds beveled jade glass. Cracks deepen locally and recede on recovery. Four large wedges split from an affected pane, tumble out of the way, and give the concealed tile room to emerge. A long wall breaks pane by pane. |
| Blossom Reel | A fixed walnut housing and turning crank wind a copper spring under a separate flower dispenser. The head slides one cell on a hit. It opens at the base on the final compression, and a traveling spray of painted petals shows the cells the sweep touches. Petal beds show where the wave leaves a collectible. |
| Watch Lantern | Jade windows show a ready Lantern. Amber windows and a moving tether identify a captured power. The tether snaps when the shutters close and fragments scatter. A separate light cue shows relighting, and a short wake and landing effect follow the Lantern when it drops. |

The Camera uses upright brass bars to make a closed cage distinct from its targeting corners. The bars separate and tumble when a neighboring match frees the power. The Launcher keeps its loaded caps in their sockets until the recorded launch events, then rotates each capsule along its flight path. Impact fragments angle away from the contact. Heavier sandstone falls sooner, and the large lid and side pieces from a retiring Spirit Chest frame the emerging Knight. [Camera and Launcher behavior in the source review](../PlayerReview/SourceEffects/README.md)

The reference sequences show both local frost damage and connected shatter, the Reel retracting before its lane discharge, and the Lantern making a caught power unavailable until a direct hit. The earlier analysis documents the cases the footage leaves unresolved. [Frost observations](../PlayerReview/FrostTrellis.md) · [Reel observations](../PlayerReview/BlossomReel/README.md) · [Lantern observations](../PlayerReview/WatchLantern/README.md)

## Unity verification

- **Levels 161 and 169.** The adjacent match cracks only the panes it reaches. The move away clears those marks. In the large reveal, each pane starts its debris animation before its covered piece appears. The HUD stays at 85 during the reveal, then shows a checkmark when the collection arrives. [Local cracks](Frames/Trellis-AdjacentMatch.webp) · [Shards](Frames/Trellis-ShardsInFlight.webp) · [Payload emerging](Frames/FrostPayload-Emerges.webp) · [Goal checked](Frames/FrostPayload-GoalSettled.webp)
- **Level 182.** The winding base stays anchored through the hit. After the guided swipe, the photographed board shows 39 moves, 24 crates, and all 24 petal beds. [Winding](Frames/Reel-Winding.webp) · [Lane discharge](Frames/Reel-LessonWave.webp) · [Settled board](Frames/Reel-LessonSettled.webp)
- **Level 185.** The landing effect follows the same motion that moves the body. The captures follow the ready, held, stunned, relit, and delivered states. [Drop](Frames/Lantern-Falling.webp) · [Hold](Frames/Lantern-ActiveLock.webp) · [Release](Frames/Lantern-Stunned.webp) · [Relight](Frames/Lantern-Relit.webp)
- **Levels 152 and 200.** The Launcher’s first cap is seated immediately before its launch and in flight immediately after it. The Camera test follows the closed bars separating when the power becomes free. [Seated cap](Frames/Launcher-SeatedPod.webp) · [Departure](Frames/Launcher-Departure.webp) · [Closed cage](Frames/Camera-CageClosed.webp) · [Released bars](Frames/Camera-CageRails.webp)

The images come from the live Windows Unity 2022.3.62f3 GameplayScreen. The video slows six captured sequences to make their motion and fragments easier to inspect. [Motion video](ObstacleMotion.mp4) · [Capture report](Evidence.json)

The Chapter 4 model check passed all 50 stages. A separate Chapter 1 cascade timing fixture stopped after level 11 with the same empty-step error on the prior runtime and the redesign. Both runs completed the same 677 checks before stopping.

## Runtime files

- Artwork, spring compression, glass fragments, and Lantern state cues. [ChapterFourArtwork.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourArtwork.cs) · [ChapterFourEffects.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourEffects.cs)
- Connected Frost goal accounting and Lantern fall rendering. [BoardPresentation.cs](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [GameplayScreen.cs](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)
- Launcher socket timing, projectile and material effects, and Camera restraint art. [ChapterTwoReferencePresentation.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTwoReferencePresentation.cs) · [ChapterThreeEffects.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterThreeEffects.cs) · [CameraBindingPresentation.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/CameraBindingPresentation.cs) · [M46AtlasBank.cs](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/M46AtlasBank.cs)
- Native checks for the action phases, body state, and rendered counters. [ChapterFourEffectReview.cs](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourEffectReview.cs) · [ChapterFourSourceImpactReview.cs](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourSourceImpactReview.cs)
