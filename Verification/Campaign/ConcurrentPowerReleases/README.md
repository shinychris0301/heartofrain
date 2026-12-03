# Power-ups struck together

## Reference playback

| Level | Video time | Observed behavior |
| --- | --- | --- |
| 82 | 70.140–70.491 s | A central TNT hits two existing TNTs at equal offsets. Both secondary bursts appear in the same captured frame at 70.390 s, with the parent blast still visible and before refill. [Video](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_255c9c5d-45b1-475b-aae9-c50933309842/Video/MV237_20261119T093557_779546300_0002.mp4) · [Before the tap](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_255c9c5d-45b1-475b-aae9-c50933309842/Screens/20261119T094003_519337600_BS_L082_CentralTNTChainRetryNoPriorInput_before.png) |
| 93 | 8.684–9.282 s | The nearer TNT visibly charges and bursts before the farther TNT. The bursts overlap, then the cleared area starts refilling. [Video](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_4125be62-79c0-4f39-8b8f-221ee2cea1f8/Video/MV237_20261121T062151_255625900_0002.mp4) |
| 128 | 6.468–6.716 s | Two winged items lift during the first blast, and the Orb begins sending rays while they are airborne. [Video](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_88365a63-d2f6-4557-8c72-5fbbea680e22/Video/MV237_20261129T024417_663654100_0001.mp4) |

The Level 82 capture brackets the two bursts to a 130 ms interval. It establishes overlap, and the source footage leaves exact engine timestamps unresolved.

## Gameplay change

The model already records each power-up's parent and contact time. Playback gave mixed items on that same contact different windups. A Bomb burst at 100 ms while a Rocket began at 280 ms. On Turtle boards, a target's fall or roll could delay an otherwise ready source as well.

Playback now gives power-ups from the same parent and exact contact time the earliest release of their group. Different contact times keep their stagger. A moving source waits until it can launch from its own cell, and a pending arrival can hold the affected payload. Flight duration, target choice, refills, obstacle damage order, scores and saves use the existing rules. A power-up already queued before a Turtle crosses it keeps its original trigger.

## Unity verification

- The Bomb-wave fixture released a Rocket, Bomb, Orb, Rain Seeker and Golden Seeker at 100 ms after the shared hit. The production GameplayScreen rendered their first release in one frame. A Rocket-wave fixture released two mixed children together, and separate controls kept the timing of a single child and two distinct wave contacts. [Gameplay capture](ConcurrentPowerRelease.webp) · [Native fixture](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ConcurrentPowerReleaseVerification.cs)
- Two Turtle fixtures covered a required refill, a held payload and a queued power-up crossing. Held Orbs and Seekers stayed visible until their next authored pose. The 72 existing Turtle strike cases, Level 51's two-Rocket refill and 28 mixed combo cases also passed. [Turtle checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoTurtleStrikeTiming.cs)
- The catalog audit exercised 2,270 scenarios across 150 levels. It found zero cross-power damage-order violations, premature obstacle removals or model-step mutations. Its broader diagnostic also groups contacts within 50 ms. The single remaining Turtle group where starts spread by more than 100 ms is a Level 76 chain with two distinct contact times and a roll and refill between them. [Catalog audit](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChainSimultaneityAudit.cs)

The verified changes are in the playback compiler, Turtle scheduler, frame sampler and feedback timing. These checks ran in Unity 2022.3.62f3. [Board playback](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs) · [Turtle playback](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) · [Animation](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [Feedback](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/FeedbackPlanPure.cs)
