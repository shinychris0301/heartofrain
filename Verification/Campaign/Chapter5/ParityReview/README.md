# Chapter 5 obstacle art, behavior and animation review

**Historical capture.** This review records the build before the 4 December playtest fixes. For the current mechanics, artwork and comparison, see the [levels 151–250 playtest](../../Levels151_250Playtest/README.md).

The Spring Reservoir, Snap Bloom and Briar Plate fit Golden Heart’s painted garden style. The main gameplay discrepancy is the Snap Bloom. Match Villains flowers catch powers delivered by a chest, and the two games send the freed power to different cells in the level 231 tutorial. The Reservoir and Briar Plate reproduce the recorded hit and collection sequences. All three have visible animation differences.

The 9.9-second comparison plays the level 231 catch and level 235 first strike side by side at quarter speed. Each panel shows its own clock. The reference panel uses the recording’s frame timestamps. The Unity panel holds each sampled gameplay frame until the next sample. [Watch the motion comparison](MotionComparison.mp4)

## Artwork at gameplay size

The comparisons use crops from the Golden Heart GameplayScreen, including the approved Chapter 4 Watch Lantern, Blossom Reel and petal beds. The Reservoir shares the Lantern’s bronze fittings and blue-green glass. Its carved stone rim and water surface give the 2×2 obstacle a distinct outline. The Bloom’s curled, warm-highlighted petals fit the earlier Reel. The Briar’s jade center, bronze frame and raised thorns fit the same board. [Nine native-scale art comparisons](ArtComparison.png)

The weaker points concern how players read state. A hit Bloom loses two small leaves against dark soil while its open head keeps almost the same silhouette. The closed bud communicates a capture but hides which power it holds. Regular tiles cover most of a flat Briar’s central engraving, leaving the raised bronze corners and rim as the visible cue. These judgments apply at the captured board size. [Opening and action crops](ArtComparison.png)

## Spring Reservoir, capsule and River Fish

| Interaction | Finding |
| --- | --- |
| Four contacts on a tank | The tank releases two two-cell capsules. Horizontal and vertical landings occur. The fish counter stays put. |
| Two contacts on a capsule | One Rocket crossing both cells of the recorded closed capsule uses one stage. A later flying power breaks that same capsule and releases two fish. Golden Heart also takes two contacts and releases two fish. |
| Two contacts on a fish | In the source, a TNT blast inflates three bagged fish while a fourth outside its reach stays small. A later Rocket witness collects an already inflated fish. Golden Heart changes the fish state on hit one and counts it on hit two. Fish fall with gravity in both stages in both games. |
| Flight and opening effects | The reference case expands in flight, then shrinks into place. Its width is approximately 247 pixels at 19.75 s and 186 pixels once settled at 20.28 s. Golden Heart grows its flying capsule from 57% to 100% of final scale. The reference capsule sheds an opaque gold lid to reveal two fish. Golden Heart already shows the fish through glass, and one of two pressure lights goes dark. |
| Final collection | The source puffer swells and pauses over its cell before flying to the counter. Golden Heart chips the glass on the first hit and sends the fish in its chipped bottle along the collection path on the last hit. |

A new capture followed the same capsule and fish through both contacts in the level 201 GameplayScreen. Controlled Hammer hits isolated the stages. The goal stayed at 20 through the first fish contact and became 19 on collection. The reference contacts shown in the comparison used a Rocket and TNT. Landing probabilities and simultaneous damage priority remain unresolved. [Compare the two state transitions](ReservoirComparison.png) · [Native collection frame](Native/FishCollection.png) · [Frame hashes and same-object observations](ReservoirEvidence.json) · [Tank and capsule film](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_45f93634-b7af-4dd5-ad2b-85c68b46d9a0/Video/MV237_20261202T003957_444272600_0001.mp4#t=19.5,20.28) · [Fish collection film](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_f6c525b8-cc15-4d89-aaf1-3c17df8a51ef/Video/MV237_20261202T004449_787244800_0001.mp4#t=68.8,70.5)

## Snap Bloom

Both games show the lower of two adjacent flowers catching the power made by the first guided square. The second guided match removes that flower, taking the immediate objective from 29 to 28, and frees the held power. These two interactions conceal a consequential difference in the capture rule. [Tutorial receipts](../../../Evidence/MatchVillains237/Setup/HungryFlower231/Observation.json)

| Event | Match Villains | Golden Heart |
| --- | --- | --- |
| Catch | The flower stretches its stem into the neighboring cell, bites the power there, and retracts. | The power travels into a stationary blossom over 0.25 seconds of simulation time. The blossom closes. |
| Release | In the filmed tutorial the power arcs two columns right and one row down. | The same two guided inputs send it one column left on the same row on all three seeds. The game selects the nearest eligible landing cell. |
| Powers delivered by a chest | After the second swipe, three flowers lunge and take newly delivered powers before another move. The publisher describes capture when a power lands beside the flower. | Capture runs when a touching match creates a power. On each of the three level 231 seeds, three selected starting powers arrived, two beside open flowers. All three stayed playable. |

This changes which powers a player can use on the next turn. The release discrepancy establishes a different result for this specific gesture. The footage alone does not establish a general reference landing formula, capture priority when multiple flowers compete, or the unlock rule for every bed configuration. [Compared capture, release and delivery frames](GardenComparison.png) · [Reference catch, 62.67–63.18 s](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6e2235de-1805-4599-9542-83c0f5c7f9f4/Video/MV237_20261203T013906_906140700_0001.mp4#t=62.67,63.18) · [Reference release and chest, 4.55–7.00 s](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6e2235de-1805-4599-9542-83c0f5c7f9f4/Video/MV237_20261203T014055_748286800_0001.mp4#t=4.55,7) · [Publisher’s archived flower description](../../../Evidence/MatchVillains237/Setup/PublishedItemsExpansion/A_375.html)

## Briar Plate

The opening Rocket on level 235 raises nine plates, leaving the objective at 36. An ordinary adjacent match leaves all nine standing. A later horizontal Rocket in the source clears one raised trap and raises three flat ones in its row, changing the goal from 36 to 35. Golden Heart reproduces the raise and clear rules. A fresh Unity model check also placed two consecutive Bomb blasts beside one plate. The first raised it and the second collected it exactly once. The publisher describes this two-hit power-up rule. Other tools and overlapping power chains lack paired tests. [Reference interaction frames](../Effects/SourceInteractions.json) · [Publisher’s archived trap description](../../../Evidence/MatchVillains237/Setup/PublishedItemsExpansion/A_376.html)

The first strike is a clear animation difference. In Match Villains, large pale lid fragments scatter into neighboring cells as the spikes emerge. In Golden Heart the bronze thorns stretch up over 0.19 seconds of simulation time, with an impact ring. Bronze chips scatter on the clearing strike. [First-hit frame comparison](GardenComparison.png) · [Reference rise, 4.32–5.56 s](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_be4bf141-b031-46b5-8654-09be729b2577/Video/MV237_20261203T023035_693964200_0001.mp4#t=4.32,5.56) · [Second Rocket, 66.75–68.25 s](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_be4bf141-b031-46b5-8654-09be729b2577/Video/MV237_20261203T023035_693964200_0002.mp4#t=66.75,68.25)

## Verification

The comparison uses local recordings of Match Villains on Android, the live M46 board and its M48 partials, Unity 2022.3.62f3 GameplayScreen captures, and the earlier Android emulator smoke run. The new native render run captured 72 frames, including six dedicated capsule and fish observations. A separate native model run exercised the three seeded flower deliveries and both Bomb hits. Video timestamps identify the source footage. Unity durations identify the presentation clock, so comparing the two as handset frame timings would require synchronized device measurements. [Film windows, hashes and native model results](InteractionEvidence.json) · [Existing Android emulator observations](../Android/README.md) · [Rendering fixture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFiveEffectsReview.cs) · [Model probe](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFiveGardenVerification.cs)

To reproduce the six extra rendered observations, enable both `HOTR_CHAPTER5_EFFECTS=1` and `HOTR_CHAPTER5_RESERVOIR_STAGES=1` for `ChapterTwoDraftVerification.CaptureChapterFiveEffects`, with `HOTR_CHAPTER_TWO_CAPTURE_OUTPUT` set to an evidence directory on E:. The separate model entry point is `ChapterFiveGardenVerification.AuditChapterFiveInteractions`. Both methods are in the `HeartOfTheRain.Verification` namespace.
