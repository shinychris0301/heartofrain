# Player review of levels 301–400

[Difficulty for every stage](Difficulty.md) · [Download the per-stage spreadsheet](Difficulty.csv) · [Opening layouts and obstacle behavior](ObstacleReview.md) · [Tutorials and booster targeting](Tutorials.md) · [Chapter endings](ChapterBoundaries.md)

## Single-instance Android playthrough

100 levels reached a result on one Android 14 LDPlayer guest using real touchscreen taps and swipes. The independent, unboosted attempts produced **11 wins and 89 move-limit losses** from 2,055 accepted board inputs. Each win credited one star and 50 coins. Each loss consumed one life after declining Continue. Opening masks, goals, move budgets, inventory and durable progress were checked on every level. [Android results by stage](AndroidResults.json) · [Touch histories and all 100 opening and result screenshots](AndroidAttempts.zip)

Each attempt began at Home with the previous stage credited in an isolated QA profile. The automated player could read visible goals and legal moves. The three first-visit lessons played at normal speed. The other 97 attempts accelerated board animations between input decisions. The archive identifies the exact APK for each attempt. Specialized crash, loading, tool and chapter-ending replays have separate receipts. The release and prior QA profile trees matched their pre-test hashes across all 94 saved files. [Device verification](DeviceChecks.json)

## Gameplay fixes

| What the player experienced | Change and verification |
|---|---|
| Level 363 could stop accepting input when a Mill Cart broke a Syrup Jar during a power chain. | The cart's impact now adds its two Syrup cells to the board snapshots used by the rest of the chain. On Android, both original move sequences broke the jar, took the floor counter from 64 to 62 and left the next move available. [Crash replays and screenshots](ObstacleReview.md#level-363) |
| On level 353, an owned Hammer, Axe or Ram could display a dim targeting instruction. Leaving the app and resuming could leave that instruction on screen after the tool disarmed. | The HUD draws the instruction above the shade and clears it on interruption. All three tools kept their stock and the board kept its 19 moves through Android Home and Resume. [Before and after](Tutorials.md#level-353-targeting-fix) |
| A cold level 301 launch offered Retry while the game was still preparing the board. | Active preparation renews the loading deadline. A deliberately slow Android opening finished in 20.92 seconds and accepted the first swipe. Unity also verified recovery from a genuine stall and a missing effect. [Loading measurements and captures](Loading.md) |

## Difficulty

Three automated play styles chose unboosted moves using visible objectives and legal actions in the Unity model. Each stage received 30 fresh attempts. The 26 stages without an initial Unity win received another 120 each. Levels **309, 311, 354, 367, 375, 376 and 391** each finished 0/150 in Unity. Guardians and Pumpkins most often remained on 309, Linen Sprouts on 311 and 354, Crates on 367 and 376, Petals on 375, and Guardians and River Fish on 391. Each has a separate verified winning route within the recorded move budget. The recorded reference player cleared 309, 311, 376 and 391 without a prior loss. [Results, remaining goals and recorded reference attempts](Difficulty.md)

<!-- independent-android-clears:start -->
The independent Android attempt cleared **level 375** in 17 of 18 moves. The three Unity strategies recorded 0/150 clears there.
<!-- independent-android-clears:end -->

The corrected Unity model settled all 6,120 fresh attempts. The initial 3,000 yielded 374 wins. The follow-up yielded 60 wins among the 3,120 attempts concentrated on the hardest openings. Those counts describe the three tested strategies. Human clear rates would require human playtests. Stage budgets and obstacle placements follow the recorded reference. [Per-level trials](DifficultyTrials.zip)

## Reference and tutorial coverage

All 100 recorded opening masks and all 5,978 visible obstacle or exposed floor-layer positions matched. Chapter 8 matched all 236 surveyed piece, layer and supply counts. Unity also cleared three saved routes per stage and restored the checkpoint after each of their 4,537 actions. Concealed key assignments, some future refill allocations and Storm Bell targeting ties are only partly visible in the original recordings. [Paired openings for 301–350](../Chapter7/Gallery.html) · [Paired openings for 351–400](../Chapter8/Gallery.html) · [Debris and tile-generation comparisons](ObstacleReview.md#destruction-and-generated-tiles)

LDPlayer showed the first-visit cards on 301, 305 and 351. On 305, an unrelated swipe left the board untouched. The two instructed swipes consumed one move apiece and lowered the case dial from 12 to 11 on the second swipe. The four free inventory-tool lessons occur earlier in the campaign. Level 353 offered a separate check of an owned tool during ordinary play. [Tutorial screenshots and gesture receipts](Tutorials.md)

Separate Android winning replays verified the chapter transitions. Level 350 opened Chapter 8 and revealed the Chapter 7 chest. Level 400 opened the Chapter 9 story, revealed the Chapter 8 chest and showed the campaign-complete notice. Each run awarded one star, 50 first-clear coins and one chapter chest. The wallet and highest playable level persisted through a cold restart. [Chapter endings and saved balances](ChapterBoundaries.md)

## Changed runtime files

- The cart spill and subsequent floor snapshots are part of the live M46 board model. [BoardModel.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [CoveredFloorPropagation409.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/CoveredFloorPropagation409.cs)
- The M47 screen clears targeting instructions and the HUD sets their draw order. [GameplayScreen.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs) · [GameplayHUD.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.cs)
- Home observes the game's actual resource and renderer preparation before timing out a launch. [HomeLevelFlow.cs](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs) · [M46AtlasBank.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/M46AtlasBank.cs) · [GameplayScreen.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)

The shared floor logic also passed 1,886 native Unity checks for earlier Rocket, Bomb, Orb and Seeker interactions. The level 4 route and checkpoint results matched their established baseline. [Earlier-campaign regression evidence](EarlierFloorRegression.zip)
