# Golden Heart 0.9.234 (423) for RuStore

The update extends the campaign from 300 to 400 levels. It adds the Crowned Guardian, the Rose Jewel Case and Rain Keys, and the Storm Bell. Obstacle impacts show debris, generated tiles animate from their source, and the level 363 Mill Cart and Syrup Jar sequence preserves floor progress. The 301–400 gameplay review includes a continuous Android clear, the booster and obstacle tutorials, and a difficulty assessment for each stage. [Gameplay results](../ComboReview301_400/README.md)

The established Android release projection built the arm64 APK directly from the current game sources. Unity reported zero build errors and warnings. The APK uses the same production certificate as 0.9.233 (422). Its SHA-256 is `c493e6d3f6de94f1a3eb9598fe4e5cffbcefc9a03939f04de5ffee8eb70bb457`. The build wrapper removed the generated Gradle export after hashing the APK. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.234_423.apk) · [Build receipt](Build.json)

The release packager now includes the Storm Bell sprites, material and shader, the updated enamel controls, and the Chapter 9 story illustration importer. The signed-artifact check follows all nine story references through the expected sprites to their textures. [Story check](StoryArtwork.json) · [Release packager](../../../Release/RuStore/BuildCampaignUpdate.py)

The independent audit verified the production package, APK Signature Scheme v2, 16 KiB alignment, both startup scenes, all 400 current board definitions, and the 383 definitions used to continue saved games from earlier builds. The APK contains the 16 new Chapter 7 and 8 obstacle resources. [Signed-package audit](PackageAudit.json)

The realme Note 60x on Android 16 upgraded in place from build 422. Android reported build 423 and the same SHA-256 as the signed APK. All six save and ledger files matched byte for byte. The app stayed closed to preserve the unfinished attempt on level 159. [Phone installation receipt](Phone/Installed.json)

The local RuStore upload bundle contains the signed APK, Russian release notes, five Russian screenshots from the native Unity GameplayScreen, and checksums. The public listing showed 0.9.233 on 12 December. Submission of 0.9.234 and its version-code reservation in the private RuStore Console remain pending. [Upload ZIP](../../../Release/RuStore/Upload/0.9.234-423.zip) · [Packet verification](RuStorePacket.json) · [Public listing check](PublicListing.json)
