# Chapter 4 obstacle effects

The revised effects draw larger material fragments that travel across the board and remain visible into refill. The tiles and obstacles hidden under frost start appearing cell by cell after their individual panes break. [Gameplay in slow motion](ImpactMotion.mp4) · [Impact comparison](ImpactComparison.webp) · [Capture manifest](Effects.json)

| Interaction | What changed | Live gameplay |
| --- | --- | --- |
| Frost Trellis | Ice facets, brass chips and a brief layer of mist mark a hit. Larger walls fracture across their full shape, with staggered debris and visible emergence of their contents. | [First hit](Frames/Trellis-FirstHit.webp) · [Wall shatter](Frames/Trellis-Shattered.webp) · [Hidden payload](Frames/FrostPayload-StillCovered.webp) · [Payload emerging](Frames/FrostPayload-Emerges.webp) |
| Blossom Reel | Winding in throws larger wood splinters from the moving tip. The final sweep sends petals and leaves down the lane, with a burst where each floor patch forms. | [Tip strike](Frames/Reel-TipRetracts.webp) · [In flight](Frames/Reel-PetalsInFlight.webp) · [Three lanes landing](Frames/Reel-LessonWave.webp) |
| Watch Lantern | A hit throws brass and glass outward. The freed power gets its own burst, while the lantern dims and relights on its existing timing. | [Release](Frames/Lantern-Stunned.webp) · [Relit](Frames/Lantern-Relit.webp) · [Delivery](Frames/Lantern-Delivered.webp) |

The reference footage shows a wide ice plume followed by falling debris on level 169, and outward discharge followed by landing on level 182. The revised effects use Golden Heart’s brass, carved wood, frost and blossoms. [Level 169 reference at the first ice impact](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_ded6a31a-4862-4ca7-9106-976dede92b6e/Video/MV237_20261130T063033_300163900_0002.mp4#t=6.25) · [Level 182 reference at the reel discharge](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_2b95c7ac-0a9f-42b2-8eee-82323e6a0a48/Video/MV237_20261130T140215_832756700_0002.mp4#t=11.25)

Unity 2022.3.62f3 captured 22 native GameplayScreen stills at 720 × 1600 and 68 samples for the slow-motion video. At the sampled level 169 reveal, 242 debris draws are visible as a previously hidden egg emerges at its assigned cell. The three-reel discharge shows 159 fragment draws. All 24 landed petal beds remain visible in the settled screen and passed individual pixel checks. [Native capture runner](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourEffectReview.cs)
