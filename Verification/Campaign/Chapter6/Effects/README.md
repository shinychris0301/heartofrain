# Linen Sprout on level 261

The source comparison covers adjacent matches, falling, power chains, hidden cases and the level 291 refill before the horizontal reels arrive. [Source and native comparisons](Parity/README.md)

The Match Villains tutorial teaches three neighboring matches to free one Mummy. Golden Heart represents that piece as a seedling wrapped in linen. The first hit exposes its eyes, the second loosens the last band, and the third sends the seedling to the target counter. The board model records each contact. The renderer uses those events to peel away the band and animate the freed sprout. [Original instruction and interaction captures](SourceInteractions.json) · [Artwork and generation prompts](../../../../ArtSource/GoldenHeart/Chapter6/ImagePrompts.md)

These are captures from the live 720 × 1600 Unity GameplayScreen. Follow the sprout in the lower-left playable cell. A review hammer hits the same piece three times so the neighboring cells stay visible for comparison. A separate model check exercises an adjacent match, falling, concealed sprouts and refill supply.

| Before contact | During contact |
| --- | --- |
| [Three bands](Sprout-3.webp) | [First band peeling](Sprout-Unwrap-3.webp) |
| [Eyes exposed](Sprout-2.webp) | [Second band peeling](Sprout-Unwrap-2.webp) |
| [Last band](Sprout-1.webp) | [Freed seedling](Sprout-Unwrap-1.webp) |

The final contact changes the model quota from 40 to 39. The goal display credits the collection on arrival. The recorder samples the live renderer and checks for the loose band on all three hits and the freed sprite on the last hit. [Frame timings](Capture.json) · [GameplayScreen verification](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixCampaignReview.cs) · [Model tests](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSixObstacleVerification.cs)
