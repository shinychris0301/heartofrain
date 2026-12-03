# Player review of levels 1–100

I chose every board move in one complete attempt on each authored opening. I won **44 levels** and ran out of moves on **56**. Chapter One accounted for 30 wins and 20 losses. Chapter Two accounted for 14 wins and 36 losses. Every level has a difficulty rating, the outcome of my attempt and a note on what made progress easy or difficult. [Difficulty by level](Difficulty.md)

I chose the moves using the current pieces, goals and available swaps and taps in a console connected to the live Unity board model. The first 50 attempts used 982 accepted board actions, including four required free tools. The earlier Chapter Two playthrough used 1,019 accepted actions and one rejected input. I replayed both journals on the final Unity 2022.3.62f3 runtime and checked the source definition, opening board, move debit, accepted or rejected input and terminal board for every level. [Chapter One inputs](ManualResults.json) · [Chapter Two inputs](../Chapter2Draft/PlayerReview051_100/ManualBoards/ManualResults.json) · [Final runtime replay](FinalReplay.json)

The Android QA player reproduced all 50 first-chapter boards through 989 taps and swipes, including the extra taps to discover and confirm free tools. The earlier Android pass recorded 1,020 touches on levels 51–100. All 100 terminal states matched my original moves, goals and result. Each level has an opening and a terminal screenshot. The first-chapter run used two isolated QA builds. The final build covers the changed Hammer and Atlas lessons. The Android tests used the Unity 6 QA player on LDPlayer. The connected failure, Continue and retry screens ran in the project's Unity 2022.3.62f3 editor. [Android levels 1–50](Android/TouchConfirmation.md) · [Android levels 51–100](../Chapter2Draft/PlayerReview051_100/Android/TouchConfirmation.md) · [Builds and receipts](Android/TouchConfirmations.json)

I also played level 5 again at normal speed, choosing every move directly from the Android screen on a fresh refill seed. After the first swipe, the hand pointed one row lower to the Seeker that had fallen there. I combined a Seeker with a Bomb, sent a vertical Rocket through the right edge, then moved a Bomb up the left side. Two adjacent Bombs covered the final three cells on move ten, with 15 moves left. This extra run is separate from the 100 difficulty ratings. [Ten touchscreen moves and screenshots](Android/TouchLevels.md) · [Where the Seeker landed](Android/TouchImages/Level005-SeekerTarget.webp) · [The last three dry cells](Android/TouchImages/Level005-ThreeToGo.webp)

## Tutorials, retries and fixes

- Levels **1, 4, 5 and 10** now show the reference opening gesture with the game's own hand, spotlight and instruction card. On level 5 the hand follows the Rain Seeker to its actual landing cell. A wrong gesture costs nothing. [Fresh level 1](Tutorials/Level001-First.webp) · [Level 5's second step](Tutorials/Level005-Seeker.webp)
- On level **12**, the player now discovers and selects the free Hammer before hitting the crate. The footer identifies it as free, including with zero owned stock. [Hammer explanation](Tutorials/Level012-Explain.webp) · [Hammer target](Tutorials/Level012-Aim.webp)
- On level **29**, certain shuffles left the player permanently waiting to use the compulsory Atlas. The fix passed every previously failing seed and all supported starter combinations. [Before](AtlasBefore.json) · [After](AtlasAfter.json)
- Levels **26 and 39** contain only powers and obstacles at the start. Their previews used to offer paid starting boosters that the board could not place. The preview now prevents selecting those boosters. Across 1,600 starter selections on the 100 levels, 1,510 were available and launched successfully. The 90 unavailable combinations were the 15 nonempty selections on each of levels 26, 39, 52, 69, 73 and 89. [Preview and launch checks](Retries.json)

The free tool lessons restart after a confirmed loss. The first-time match instructions and information cards stay closed. The Guardian Seal and Turtle repeat their required moves. I also followed my full losing games on levels 13 and 30 through the Continue offer, confirmed exit and played the retry. [Tutorial-by-tutorial results, reference footage and screenshots](Tutorials.md)

## Obstacles and difficulty

Levels **19, 48 and 50** cleared on my final move. On 33 I released 55 spirits and still needed 45 more. On 45 I cleared every egg and both seals but left eight floor cells. In Chapter Two, 56, 66, 88, 93, 95, 98 and 99 exhausted my attempt and all ten comparison attempts per level. Existing winning routes cover those boards. These are observations from specific runs. [Stage observations](Difficulty.md) · [Chapter Two seed study](../Chapter2Draft/PlayerReview051_100/Difficulty.md)

The comparison records the approved Golden Heart adaptations, including its grass beds, Spirit Boxes, cabinets and Guardian Seals. Some layouts and move allowances differ deliberately from Match Villains. Level 49 starts from the reference's post-tutorial crate count. The playtest retained the approved masks, objectives, move allowances and obstacle artwork. [Obstacle and layout review](Reference.md) · [Source frames and counts](ReferenceOpenings.csv)

In Chapter Two the earlier review corrected paid-tool contacts on exposed soil, Hammer charges on locked Safes, the Turtle's opening swap with starting boosters and the optional Camera hints. Its Android receipts show the stock and objective counts before and after the fixes. The Knight and Sword Rack use the approved garden artwork. [Chapter Two changes and files](../Chapter2Draft/PlayerReview051_100/README.md) · [Art and asset review](../Chapter2Draft/AssetReview074_100/README.md)

## Runtime files changed in this pass

| Player-facing change | Files |
| --- | --- |
| Early lessons, Hammer discovery and retry handling | [OpeningMatchLesson.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningMatchLesson.cs), [LaserOpeningGuide442.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/LaserOpeningGuide442.cs), [GameplayScreen.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs), [HomeLevelFlow.cs](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs) |
| Mandatory Atlas shuffle | [BoosterRulesPure.cs](../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterRulesPure.cs) |
| Eligibility for starting boosters on authored boards | [StartingPowersPure.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/StartingPowersPure.cs) |

## Reproduction

The native tests use an isolated profile. Run [Run.ps1](Run.ps1) for all teaching levels and the control, and run it with `-NaturalLoss` for the two full-length losing routes. [Run-Atlas.ps1](Run-Atlas.ps1) exercises the shuffle regression. The [manual Unity host](../Chapter2Draft/PlayerReview051_100/ManualBoards/Start-ManualBoards.ps1) accepts `-Chapter 1` or `-Chapter 2` and `-Verify -Journal <path>` to replay the recorded decisions. [Connected test source](PlayerCampaignReview.cs) · [Atlas regression source](FreeAtlasReview.cs)
