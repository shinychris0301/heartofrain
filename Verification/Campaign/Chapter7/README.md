# Chapter 7 · Yaroslav's Open Courtyard

Levels 301–350 continue the local Golden Heart campaign. The gallery pairs each opening from the 720 × 1600 Unity GameplayScreen with the recorded Match Villains opening. Each pair links to the photograph, its cell ledger, and the playable level definition. [All 50 opening comparisons](Gallery.html) · [Capture manifest](CaptureManifest.json)

## Board reconstruction

The chapter has 4,160 playable cells across fifty boards. The masks, move allowances, visible obstacle footprints and opening goal counts come from the reference ledgers. The 1,127 visible regular colors map to Leaf, Heart, Sun and Water Drop. Golden Heart supplies a deterministic regular color at 93 positions where an entry power obscures the underlying tile. Level 331 keeps its authored Rockets. [Per-level source records](Sources.json) · [Recorded openings and move traces](../../Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.html)

The recordings also show pieces concealed at entry. Level 303 has nine more Guardians under Emerald housings. On level 327 the Spirit Boxes reveal forty Linen Sprouts. On level 330 the outer green vaults conceal a chamber of coins and Linen Sprouts and three separate Rose Jewel Cases. [Level 303](Gallery.html#level303) · [Level 327](Gallery.html#level327) · [Level 330](Gallery.html#level330)

Some concealed key orientations and assignments to neighboring cases remain inferred where the footage shows overlapping releases. The equal split of the level 309 Guardian refill between its two supply columns is also inferred. The authoring notes identify these assumptions by level, and the key ledger gives the source video hashes and times used to place the keys. [Concealed layers and assignments](reviewed_layers.json) · [Key footage](KeyFootage.json)

## New obstacles

| First level | Golden Heart design | Interaction |
| --- | --- | --- |
| 301 | Crowned Guardian, carved wood with a bronze crown | A power hit knocks off the crown. A subsequent adjacent match or direct power hit frees the exposed Guardian and credits the goal once. Guardians fall when their support clears. |
| 305 | Rose Jewel Case, rose stone behind framed glass, with brass Rain Keys | A case occupies nine cells. Uncover the whole footprint of a key to release it. It travels to its assigned dial. The last key opens the case, clears the footprint and credits one jewel. |

On level 305 the two first-visit swipes uncover the ends of the same key. The first takes Soil from 70 to 67 with the dial still at 12. The second leaves 65 Soil and turns the dial to 11. The model supplies the photographed refills for those two matching patterns. The guide checks the player's actual board before showing either swipe. [Original guided gestures and counters](../../Evidence/MatchVillains237/Derived/L305_A1_ResumeCheckpoint/Observation.json)

The crown tumbles clear with a spray of brass chips. Collecting the exposed Guardian scatters wood splinters and petals. On final Rain Key delivery the lock flashes and the case throws larger brass and glass fragments beyond its footprint as tiles refill. Reduced motion uses fewer fragments and shorter travel. [Normal and reduced-motion captures](Effects/README.md) · [Original artwork](../../../ArtSource/GoldenHeart/Chapter7)

## Verification

The independent comparison reads the actual Unity board snapshots. It checked the 4,160-cell masks, every visible regular color, 2,936 obstacle and exposed-layer positions, 186 grouped objects and the four fixed Rockets on level 331. The previous 300 level files and their ordered asset GUIDs match the signed build 422 audit. [Reference audit](Review/ReferenceAudit.json) · [Native opening snapshots](Review/NativeOpeningSnapshots.zip) · [Audit script](review_reference.py)

All fifty levels cleared on the standard opening and both configured retry seeds in Unity 2022.3.62f3. The 150 winning replays used 2,351 ordinary swaps and taps, restoring the checkpoint after every move. No tools, extra moves or inventory were spent. The solver could inspect future refills. A separate forward-only policy won 13 of 150 attempts across nine levels and reached the move limit on the others. Human difficulty is unmeasured. [Native route results](RouteResults.json) · [Winning replays](WinningReplays.zip) · [Forward-only attempt results](ForwardPlayer.json)

Each standard route also played to a win through the rendered Unity GameplayScreen. All 50 boards reached zero remaining goals within the reference move budget, using 788 swaps and taps in total. Level 350 cleared in 13 of its 16 moves. [Per-level rendered play results](PlayVerification.json)

Four Android touch checks covered the Guardian introduction, the two guided Rain Key swipes, three concealed cases on level 330 and the chapter finale opening. The checks used one LDPlayer guest with a separate gameplay QA application and disposable profiles. [Android inputs and screenshots](LDPlayer/README.md)

A later player-perspective pass ran all fifty levels to settlement on LDPlayer slot 1. It also sampled 2,820 fresh-seed Unity attempts to assess each stage. The pass caught and fixed the level 305 tutorial card covering the live Rose Jewel Case dial. The revised tutorial passed on the same guest. [Player review, difficulty and tutorial evidence](PlayerReview/README.md)

Unity also verified that a player who has cleared level 300 can start 301 and that completing level 350 settles the chapter reward once. The existing Chapter 8 illustration is bound to the new frontier. The 450 archived winning routes from levels 151–300 passed again. The separate historical Chapter 6 authoring rebuild still requires the unavailable level 141 layout ledger. The release 422 file and catalog comparison covers all 300 earlier levels. [Campaign integration checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSevenCampaignReview.cs) · [Earlier file and catalog audit](Review/ReferenceAudit.json)

The chapter changes cover the level definitions and catalog, the M46 board and checkpoint model, the obstacle renderer and sprites, the first-visit lesson, and the Home chapter frontier. [Level definitions](../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels) · [Obstacle rules](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterSevenObstacleRules.cs) · [Board rendering](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterSevenPresentation.cs) · [First-visit lesson](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningMatchLesson.cs)

## Reproduce the review

Run the source checks from the project root using the project Python environment. The Unity runner uses the installed 2022.3.62f3 editor and writes its working files under `.verification-cache/Chapter7` on E:.

```powershell
./.venv/Scripts/python -B Verification/Campaign/Chapter7/author_levels.py --check
./.venv/Scripts/python -B Verification/Campaign/Chapter7/bind_catalog.py --check
./.venv/Scripts/python -B Verification/Campaign/Chapter7/review_reference.py
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Verify
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Routes -RetrySeeds
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Replay
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Openings
./.venv/Scripts/python -B Verification/Campaign/Chapter7/opening_gallery.py
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Effects
./.venv/Scripts/python -B Verification/Campaign/Chapter7/package_effects.py
powershell -ExecutionPolicy Bypass -File Verification/Campaign/Chapter7/run_review.ps1 -Stage Regression
```
