# Golden Heart 0.9.233 (422) release verification

## Fixes and Unity checks

- **Chapter 7 artwork.** Android packaging now stages the approved Chapter 7 Sprite importer. A release check resolves all seven direct story artwork bindings in the signed APK, from the Home reference through the Sprite to its texture. The check reproduced the missing importer and null reference in build 421. [Release wrapper](../../../Release/RuStore/BuildCampaignUpdate.py) · [Artwork verifier](../../../Release/RuStore/VerifyStoryArtwork.py) · [Build 421 baseline](../Release421/VisualAudit/Chapter7SignedBinding.json)
- **Local Profile.** Profile reads the saved level, chapter, chapter progress, and stars for device-only players. The isolated Unity fixture reproduced the blanks in build 421 and rendered the four saved values with the fix. It also checked the local name, rename persistence, and configured server-profile behavior. [Native results and before-and-after captures](LocalProfile/README.md) · [Profile code](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/ProfilePage.cs) · [Account and profile authority](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/ServerProfilePage83.cs)
- **Petal previews and retries.** The Petal icon remains visible with a localized hint explaining that Blossom Reels leave petals. This applies to the 35 levels with a generated Petal goal. Unity checked 600 preview and retry layouts across all 300 levels, including the other goal counts, and rendered both cards in all five languages. [Petal verification and captures](../PetalPreviewClarity/README.md)

## Signed Android package

Version 0.9.233 (422) uses the existing production signing certificate for `com.heartoftherain.game`. Unity compiled and exported the corrected player. Gradle could not resolve the full VK runtime dependency chain, so the existing release recovery combined the fresh Unity export with the verified Android app layer from build 417. The recovery checked 1,323 unchanged Android app entries and removed the generated Gradle export after verification. [Build receipt](Build.json) · [Packaging recovery](AndroidPackageRecovery.json)

The independent signed-package audit verified Android API 26 minimum and API 36 target, arm64, production signatures, 16 KiB alignment, and source and serialized bytes for all 300 level definitions. It found the compiled Profile change and Petal hint and verified the retained launch artwork, inventory portraits and five-seeker rule. The story artwork audit resolved all seven signed Sprite and texture bindings. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.233_422.apk) · [Package audit](PackageAudit.json) · [Story artwork audit](StoryArtwork.json)

## LDPlayer verification

The signed APK upgraded 0.9.232 (421) in place on LDPlayer slot 1. The installed APK matched the signed file byte for byte. The original profile, preferences, and ledger files matched before launch. The test used disposable saves and restored the original level 151 profile and preferences afterward. [Upgrade receipt](Install.json) · [Android check results](Android/Checks.json) · [Save restoration](OriginalRestored.json)

- The device-only Profile displayed level 173, chapter 4, progress 22/50, and 172 stars from the test save. [Profile stats](Android/ProfileStats173.webp)
- Level 251 displayed the Petal hint on the normal preview and on Retry after exiting. The level opened with 25 moves, and the confirmed exit spent one life. [Preview](Android/Preview251.webp) · [Retry](Android/Retry251.webp)
- A save at the end of level 300 opened Chapter 7 with the approved illustration on both pages. Closing the reader granted the Chapter 6 chest once and showed the campaign completion notice. [Chapter 7 opening](Android/Chapter7Opening.webp) · [Chapter 7 ending](Android/Chapter7Ending.webp) · [Chapter reward](Android/Chapter6Chest.webp) · [Campaign completion](Android/CampaignFrontier.webp)

A separate level 50 first clear verified the direct transition to Chapter 2 and the shared chapter chest. The LDPlayer video shows the winning swipe, both story pages, the rising prizes and the level 51 preview. [Level 50 demonstration](LDPlayerLevel50/README.md)

## Physical handset installation

The realme Note 60x upgraded in place from build 420 to 422. Android reported the expected version and exact APK hash. All six save and ledger files matched byte for byte. The app stayed closed after installation because the save contained an unfinished attempt on level 157. [Installation receipt](Phone/Installed.json)

## RuStore handoff

The local upload bundle contains the signed APK, Russian release notes, six screenshots from the installed Android build, and the package checksums. The ZIP members and screenshot provenance were verified. Console submission is pending. [Upload ZIP](../../../Release/RuStore/Upload/0.9.233-422.zip) · [Packet receipt](RuStorePacket.json)
