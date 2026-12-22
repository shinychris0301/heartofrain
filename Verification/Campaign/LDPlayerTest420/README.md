# Chapter openings on Android build 420

Golden Heart 0.9.231 (420) contains the approved chapter transition. A first clear of a chapter’s last level opens the next chapter’s story. The shared reward chest appears after the player leaves the reader. [Unity Play Mode level 50 replay](../ChapterOpening/Level50/README.md) · [Level 300 save recovery](../ChapterOpening/Recovery/README.md)

The signed APK contains a fresh Unity export with all 300 levels. The package check matched the five chapter-transition sources and found the new story and save symbols in the packaged IL2CPP metadata. Gradle’s local dependency cache was incomplete, so the build reused the verified Android app layer from signed build 417. The package passed signature, ARM64 and 16 KiB alignment checks. The generated Gradle export was removed after signing and hashing. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.231_420.apk) · [Build receipt](Build.json) · [Package verification](AndroidPackageRecovery.json)

LDPlayer slot 1 upgraded from 419 to 420. The installed base APK matched the signed test package. The original primary and backup saves, preferences and reward ledger files matched before first launch. [Installation receipt](Install.json)

A disposable profile started level 50 through the normal Home and level preview screens. Seven Android swipes and one tap cleared the board with 16 moves left and no inventory items used. The settled win opened Chapter 2 on its Opening page. Next, Back and Done worked. Done revealed the Chapter 1 chest, and Continue confirmed one reward receipt and enabled the level 51 preview. [Chapter 2 Opening](OnDevice/Level50/StoryOpening.webp) · [Chapter reward](OnDevice/Level50/ChapterReward.webp) · [Level 51 preview](OnDevice/Level50/PreLevel51.webp) · [Player inputs and reward receipt](OnDevice/Level50/Verified.json)

After the test, all five original save and ledger files and the preferences matched their pre-test bytes. The app reopened with the original level 151 profile on its available Daily Gift. The test left the gift awaiting the player’s tap. The wallet, attempt history and reward journals matched on relaunch. [Restoration](OnDevice/Level50/OriginalRestored.json) · [Original profile on build 420](OnDevice/Level50/OriginalPlayerFinal.webp) · [Relaunch receipt](OnDevice/Level50/OriginalFinal.json)

## Physical Android handset

The realme Note 60x on Android 16 upgraded in place from build 417 to the exact signed build 420 from the RuStore bundle. All six save and ledger files matched byte for byte before first launch. Golden Heart resumed Home at level 131 with the player’s progress, wallet, inventory, and reward and attempt history preserved. The startup check saw no managed exception, Android fatal error or rendering error. [Installation](Phone/Installed.json) · [Launch receipt](Phone/Launch.json) · [Handset Home](Phone/Home.webp)

## RuStore testing

The local upload bundle contains the tested APK and its checksum, Russian release notes, five Android phone screenshots and the player test plan. The archive has a separate checksum. The package check matched all 2,389 staged source hashes and the signer of the archived 0.9.213 build. The public catalog displayed 0.9.213 on 7 December 2026. Code 420 availability and submission remain pending in RuStore Console. [Upload bundle](../../../Release/RuStore/Upload/0.9.231-420.zip) · [Archive checksum](../../../Release/RuStore/Upload/0.9.231-420.zip.sha256) · [Package receipt](RuStorePacket.json) · [Public listing receipt](RuStorePublicListing.json) · [RuStore closed alpha testing instructions](https://www.rustore.ru/help/developers/publishing-and-verifying-apps/app-publication/testing/alpha-testing)
