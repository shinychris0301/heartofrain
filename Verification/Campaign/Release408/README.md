# Golden Heart 0.9.219 (408) release verification

## Signed package

The owner approved the bronze board border shown on the signed build on 4 December 2026. The approved renderer is already included in the audited APK. [Board border comparison](../Release407/BoardBorderComparison.webp)

After approval, the RuStore upload APK was checked again against the signed build and checksum file. Signature and 16 KB alignment passed. All three Russian submission screenshots matched the captured Android pixels. The Windows HTTPS retest timed out before HTTP for health, readiness, privacy, terms and support. The RuStore control returned HTTP 200. [Post-approval verification](ApprovedReleaseRecheck.json)

The 292,274,176-byte RuStore APK uses the production signer, arm64 libraries and 16 KB alignment. The SHA-256 digest is `067e0f4b91245330591230c0cf0e1b1e9d23b885408de50ad9354c86a0de2a98`. Inspection of the signed Unity resource index found all 20 Chapter Five resources, with their Sprite and Texture2D references and visible pixels matching the source artwork. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.219_408.apk) · [Build receipt](Build.json) · [Manifest and native libraries](ManifestAndLibraries.json) · [Packaged Chapter Five artwork](ChapterResourceContainers.json)

## Chapter Five artwork

After the Chapter Four chest, build 407 displayed a white rectangle beside the objective of 20 River Fish in the level 201 preview. Its packaged Unity resource index lacked all 20 Chapter Five artwork entries. The preview and in-game HUD both requested the approved free-swimming fish sprite. The release packaging script had omitted the resource directory that supplies it. [Signed 407 preview](../Release407/Campaign/L201-Preview.webp) · [407 package resource audit](../Release407/ChapterResourceContainers.json)

The level 201 preview on signed build 408 now displays the orange River Fish beside the target of 20. The side-by-side Android captures show the correction at the same display resolution. [Signed 408 preview](Features/Chapter5/L201-Preview.webp) · [407 and 408 comparison](Features/RiverFishPreviewComparison.webp)

The RuStore build now stages all 20 approved Chapter Five PNGs with their Unity import settings. It also checks the River Fish, Bloom and Spike Trap goal images before building. The frozen build comparison records 40 additional staged inputs and the same runtime source and board renderer as build 407. The existing artwork supplies the preview, HUD, board actors and effects. [Packaging change](../../../Release/RuStore/BuildCampaignUpdate.py) · [Staged input comparison](ChangedStagedInputs.json) · [Source and importer hashes](Unity/Previews/StagingSource.json)

Unity 2022.3.62f3 loaded every Chapter Five sprite by its runtime resource path. The native Play Mode test resolved all 804 configured goal entries across 250 levels and 25 distinct goal families. The three affected goal families appear 35 times on 31 levels. For all 21 River Fish entries, 10 Bloom entries and 4 Spike Trap entries, the preview and gameplay HUD resolved the same approved sprite. The rendered level 201 GameplayScreen shows the River Fish counter and five reservoirs in their opening positions. [Goal-by-goal audit](Unity/Previews/PreviewGoals.json) · [Level 201 gameplay](Unity/Previews/L201-Opening.png)

| First appearance | Visible objectives in the corrected Unity preview | Native capture |
| --- | --- | --- |
| 201 · River Fish | 20 River Fish | [Level 201 preview](Unity/Previews/L201-Preview.png) |
| 231 · Bloom | 29 Blooms | [Level 231 preview](Unity/Previews/L231-Preview.png) |
| 235 · Spike Trap | 2 Cameras and 36 Spike Traps | [Level 235 preview](Unity/Previews/L235-Preview.png) |

Two Chapter Four controls retained their working goal art through the same preview component. [Level 161 preview](Unity/Previews/L161-Preview.png) · [Level 200 preview](Unity/Previews/L200-Preview.png)

## Android campaign evidence

Build 408 upgraded the same dedicated LDPlayer instance from 407 and preserved the QA save bytes and the prior presence of both files. All 19 menu checks passed on that instance, including settings, inventory, account, profile, events and the main tabs. The app log check reported zero tracked managed, native, rendering or ANR errors. [In-place Android update](Campaign/UpgradeSlot2.json) · [Menu observations](Features/MenuSmoke.json)

After the owner approved the border, build 408 upgraded signed build 407 on the physical realme Note 60x running Android 16. The installed APK matched the signed file and both saves were byte-identical before launch. The app reopened the saved level 46 continuation with the same checkpoint, progress, currency and inventory. The life count replenished from four to five after the cold launch. [Physical installation](Phone/Installed.json) · [Start-up check](Phone/Launch.json) · [Continuation verification](Phone/ContinuationVerification.json)

The same guest opened the preview and board and played the first touch on levels 151, 161, 173, 177, 181, 182, 185, 192, 200, 201, 231, 235 and 250. All 13 move counters decreased by exactly one, with zero monitored managed exceptions, native fatal errors, rendering errors or ANRs. The River Fish introduction changed from 30 to 29 moves, Bloom from 23 to 22, and Spike Trap from 38 to 37. The level 250 mixed-goal board changed from 22 to 21. The index includes all 39 signed preview, opening and first-touch images, the input coordinates and the available motion recordings. [Build 408 device regression](Campaign/DeviceRegression.json)

5 December 2026. A full normal-speed run of levels 201–250 produced 50 first clears and 749 accepted touchscreen moves on the same Android test guest, without selecting a starting booster. The Chapter 5 chest awarded 1,000 coins and three of each tool and starting booster once and retained the grant through a cold launch. Level 249 exposed a visual duplicate decrement on sculpture collection. The subsequent native regression reproduced that problem and the same issue for Launchers, then verified the correction across the original level 249 and 250 routes. [Full Android results](Chapter5Android/GameplayResults.md) · [Chapter 5 finale](Chapter5Android/Chapter5Finale.json) · [Goal-counter regression](../Release409/GoalFlightHud/README.md)

All 50 levels from 151 through 200 settled a first clear on signed build 407, using 825 accepted touchscreen inputs across the 50 reported runs. Each level awarded 50 coins and one star, with five lives remaining and zero starting boosters used. The Android logs recorded zero monitored managed exceptions, native fatal errors, rendering errors or ANRs. The move counter matched the authored budget on every opening. [Per-level CSV](../Release407/Campaign/LevelResults.csv) · [Device results](../Release407/Campaign/DeviceResults.json)

The tested routes used 8–30 moves, with a median of 16.5 and a median of 5 moves remaining. Levels 158, 169, 186 and 191 finished on their last available move. Two independent level 154 seeds took 24 and 10 moves out of 25, which illustrates the limits of estimating player difficulty from a single assisted route. [First level 154 save recovered after restart](../Release407/Campaign/PriorAttempts/L154-4184200474/DurableOnReboot.json) · [Second level 154 clear](../Release407/Campaign/L154.json)

The signed build 407 gallery covers every opening from 151 through 200 at 900 × 1600. It shows the move and objective panels, board art, toolbar, and the guided introduction overlays on 181, 182 and 185. On level 192, the Blossom Reel petal counter rose from 0 to 10, 18 and 31 on successive turns. The recorded touchscreen route then collected the generated petals and settled the level. [Levels 151–160](../Release407/Campaign/AndroidBoards151-160.webp) · [161–170](../Release407/Campaign/AndroidBoards161-170.webp) · [171–180](../Release407/Campaign/AndroidBoards171-180.webp) · [181–190](../Release407/Campaign/AndroidBoards181-190.webp) · [191–200](../Release407/Campaign/AndroidBoards191-200.webp) · [Level 192 HUD](../Release407/Campaign/L192-HUD.webp) · [Level 192 first-clear receipt](../Release407/Campaign/L192.json)
