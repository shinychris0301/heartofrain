# Spring Reservoir prototype

These screenshots and receipts document the original 69-cell prototype. Two offset Spring Reservoirs hold eight River Fish in total. The opening gives the player 28 moves, 20 legal swaps, and the four standard Golden Heart tile colors. The campaign now uses the photographed 76-cell layout with five reservoirs. [Campaign level 201](../Gallery.html#level201) · [Prototype opening](Opening.png) · [Prototype definition](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/SpringReservoirPrototype.json)

Open the project in Unity 2022.3.62f3 and choose **Golden Heart → Play Spring Reservoir Prototype** to replay this historical fixture using the normal GameplayScreen input and playback.

## Spring Reservoir

| Stage | Player action and feedback |
| --- | --- |
| Reservoir | Adjacent matches or direct power hits turn off four pressure lights. One impact across several cells of the same reservoir costs one light. The final hit throws limestone, glass, and bronze fragments and releases two capsules into the reservoir's footprint. [First hit](ReservoirImpact.png) · [Break](ReservoirBreak.png) |
| Capsule | Two contacts open each capsule. Two fish leave on separate arcs and ripple as they land. [Release](CapsuleRelease.png) |
| River Fish | One contact chips the glass. The final contact frees the fish and animates it to the counter. The objective changes on collection. [Collection](FishCollection.png) |

The two-contact capsule and fish stages and the release placement are draft rules for the interactions the footage leaves open. The painted limestone, jade enamel, brass, and turquoise glass follow Golden Heart's established material palette. [Reference observations](../MechanicsReview.md) · [Gameplay motion](SpringReservoir-Motion.mp4) · [ImageGen source sheets and prompts](../../../../ArtSource/GoldenHeart/Chapter5/ImagePrompts.md)

## Verification

The real Unity GameplayScreen cleared the standard-seed route in four moves and captured the four interaction stages. The motion clip uses two sequences sampled at 30 frames per second, with short holds around the cuts. Model routes cleared the standard seed and the two retry seeds in 4, 6, and 5 moves, with all eight fish accounted for and 15 exact checkpoint restores. A separate model fixture checked adjacent contact, a Rocket crossing the whole footprint, and 16 controlled contacts through both release stages and collection.

All 50 Chapter 4 regressions passed. The new rules also reproduced all 150 published Chapter 4 routes and their 1,986 checkpoint restores. The review was performed in native Unity. Android gameplay and human balance trials remain unverified. [Cleared board](Cleared.png) · [Hashes, seeds, and native logs](Evidence.json)
