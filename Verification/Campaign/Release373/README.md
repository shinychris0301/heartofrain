# Golden Heart 0.9.184 · RuStore update 373

On 27 November 2026 the owner approved levels 73–100. The approval binds each board and its native Unity opening screenshot to the signed update for the existing Golden Heart listing. Build 372 completed the full Android playthrough. Build 373 has the same 100 level definitions, 453 gameplay art resources and 41 audio bindings. [Approved boards and openings](../Chapter2Draft/Approvals/Levels073-100.json) · [Comparison gallery](../Chapter2Draft/Comparison.html#level73) · [100-level playthrough](../Release372/Levels.md) · [RuStore update packet](../../../Release/RuStore/GOLDEN_HEART_0_9_184_373.md)

The public Golden Heart listing displayed version 0.9.171 on the date of verification. Build 373 uses the existing production package and signing identity. [Public listing check](PublicListing.json) · [APK signing and package checks](Package.json)

## Returning from the 50-level release

On a dedicated Android 14 emulator, the signed 0.9.171 APK showed the previous end-of-campaign notice for a player with 50 clears. Installing build 373 over build 360 preserved the primary and backup saves byte for byte. On first launch the player kept all 50 attempts and 50 stars, received the Chapter 1 chest on Home, and opened level 51. Coins increased from 3,750 to 4,750 and all eight booster counts increased by three. A cold restart kept the wallet and the single chest claim. [Old campaign end](DirectUpgrade/L051-PreviousCampaignEnd.webp) · [Updated Home](DirectUpgrade/L051-UpdatedHome.webp) · [Level 51](DirectUpgrade/L051-LevelPreview.webp) · [Upgrade result](DirectUpgrade/Result.json)

## Project cleanup

Cleanup removed 6.77 GiB from the project and 19.72 GiB from retired build workspaces. The largest items were Unity import caches and three packaged QA Gradle exports. Four intermediate APKs matched retained signed copies. Two retired test projects had 2,426 duplicate artwork files matching both the current assets and their Git versions. The original artwork and GUID metadata remain available. The release check verified the signed APK and all 1,868 staged source files after cleanup. [Cleanup inventory](WorkspaceCleanup.json) · [Recoverable artwork paths and hashes](RetiredArtCopies.sha256)

The before-and-after inventory matched all 33,511 file identities across six MatchVillains reference directories for footage, screenshots, caches, ledgers and comparison evidence. The 72 distinct source files cited by the 50 Chapter 2 level ledgers also matched their recorded content hashes. [Reference verification](WorkspaceCleanup.json)

## Chapter 3 canal painting

[See the before-and-after detail at original screen pixels](DetailComparison.png) · [Corrected Android Home](Home-373.png) · [Corrected tall-screen Home](TallHome-373.png) · [Signed 0.9.184 APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.184_373.apk)

Build 372 shipped the Chapter 3 painting as a 576 × 1024 ASTC 8×8 texture. Home, the Journey reader and the Chapter 2 finale expanded that gallery-size image to fill the screen. Fine detail was lost in Peter’s face, the embroidered sleeves and the timber village. [Previous Android Home](Home-372.png)

The original 941 × 1672 RGB master was recovered. Running it through the original gallery export reproduced the approved 720 × 1280 JPEG byte for byte, with SHA-256 `0e89a32eba930a5e40cecf9e6a0ad8bd1598bcd1eb8d3c1dc60897814bc06dbb`. The full-resolution master includes the approved wooden level and brass plumb bob in Boris’s hands. The gallery archive retains its original delivery. [Recovered master](../../../ArtSource/GoldenHeart/ChapterIllustrations/Masters/Chapter003.png) · [Gallery export](../../../ArtSource/GoldenHeart/ChapterIllustrations/Chapter003.jpg)

The runtime JPEG is now encoded directly from the master at native size, with full chroma resolution. Its importer uses RGB24 on Android. Home, Journey and the finale use the existing sprite GUID, `2019e78c97524b208a82040366e82d04`. There is one shared canal texture, requiring 4.50 MiB for the pixels, up from 144 KiB in build 372. [Runtime painting](../../../Unity/Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg) · [Importer](../../../Unity/Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg.meta)

Unity 2022.3.62f3 passed 1,920 narrative checks, 54 chapter transition checks and 1,718 Journey gallery checks. The chapter test cleared level 100 and captured the Chapter 3 reveal, the canal on Home and the newly unlocked reader. The narrative suite now checks the shared sprite’s dimensions and Android import format. [Three in-game screens](UnityScreens.jpg) · [Native chapter test](ChapterTransition.json) · [Narrative checks](Narrative.json) · [Gallery checks](Gallery.json) · [Regression check](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/GoldenHeartNarrativeReview.cs)

## Signed Android comparison

The previous and corrected APKs ran with the same 100-clear player on an Android 14 emulator. At 900 × 1600, the four sampled areas of the village, clothing and characters measured 26.23–27.84 dB against the master on build 372 and 49.12–49.64 dB on build 373. At 1080 × 2400, both sampled areas improved from about 26 dB to over 51 dB. The comparison uses the same center crop as Home, samples areas clear of controls and compares each rendered pixel with the source. Higher values represent a closer match. The detail sheet shows screen pixels at their original size. [Measurements and texture dimensions](ArtQuality.json) · [Before at 900 × 1600](Home-372.png) · [After at 900 × 1600](Home-373.png) · [Before at 1080 × 2400](TallHome-372.png) · [After at 1080 × 2400](TallHome-373.png)

After upgrading the completed player to build 373, I opened both Chapter 3 reader pages, replayed the Chapter 2 ending from Journey, and returned Home. Each surface displayed the restored canal painting. The save kept its 100 clears, 104 attempts, two chapter rewards and 8,250 coins. [Reader](Journey/Journey-Chapter3.webp) · [Second reader page](Journey/Journey-Chapter3Ending.webp) · [Canal during the finale](Journey/Journey-ReplayingFinale.webp) · [Home after replay](Journey/Journey-HomeAfterReplay.webp) · [Android result](Journey.json)

The signed APK contains the full 941 × 1672 texture. Its decoded RGB pixels measured 50.32 dB against the original master. All 97 other gallery textures matched their build 372 copies byte for byte. The release check also compared all 100 gameplay definitions, 453 gameplay resources and 41 audio bindings against build 372. The release builder reported zero errors and zero warnings and removed its Gradle export after hashing the APK. [Build delta](BuildDelta.json) · [Package checks](Package.json) · [Build receipt](Build.json) · [RuStore packet](../../../Release/RuStore/GOLDEN_HEART_0_9_184_373.md)
