# Golden Heart 0.9.238 (427) · Android release candidate

21 December 2026

[Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.238_427.apk) · [Handoff ZIP](../../../Release/RuStore/Upload/0.9.238-427.zip) · [ZIP checksum](../../../Release/RuStore/Upload/0.9.238-427.zip.sha256) · [Russian notes](../../../Release/RuStore/Upload/0.9.238-427/WhatsNew.ru.txt)

**Hold publication until online sign-in succeeds.** The signed APK is installed on the realme Note 60x. The phone passed the update, checkpoint recovery, background resume and a second cold launch. Online identity failed during both cold launches. Nothing was submitted to RuStore. Code 427 follows the local builds. Availability in the publishing console has not been checked.

## Physical phone

The realme Note 60x (RMX3938, Android 16, 720 × 1600) upgraded in place from 424 to 426 and then to 427. The original installation date remained intact. All six game save and ledger files matched their respective pre-update copies byte for byte before each first launch. The installed APK, LDPlayer APK, local candidate and APK in the ZIP have the same SHA-256 digest.

| Check | Result |
| --- | --- |
| [Upgrade to 426](../Release426/Phone/Installed.json) and [initial observation](../Release426/Phone/Startup.json) | The phone restored an unfinished Level 176 attempt. Daily Gift appeared on top of Continue. A due life refill took the balance from four lives to five. |
| [Upgrade to 427](Phone/Installed.json) and [first cold launch](Phone/FirstLaunch.json) | Android activity start took 1,467 ms. Continue was visible on the saved board. |
| [Resume](Phone/Resume.json) | Android returned to the same process in 125 ms after the game went to the background. |
| [Cold restart](Phone/ColdRestart.json) | Android activity start took 844 ms. The same saved attempt and offer returned. |

Android activity timings exclude the rest of the Unity loading sequence. No game crash, Android not-responding event or critical Unity error was observed during the phone tests. The device graphics allocator logged format warnings. The observed screens rendered normally.

The phone had 175 completed levels and 175 stars. Its saved board, attempt ID, earlier attempts, inventory and purchases stayed intact. The game refreshed its time-limited Continue quote. While 426 was open, one daily gift entry increased the balance from 32,100 to 32,150 coins. The test sent no taps to collect it. The source of that interaction was not established. Build 427 preserved 32,150 coins and five lives without a second grant. No continuation, purchase, ad or level exit was selected. The phone was returned to its home screen.

[Local 426 screen](file:///F:/HOTR_BuildTemp/Release426QA/Phone/Private/UpgradeSettled.png) · [427 first launch](file:///F:/HOTR_BuildTemp/Release426QA/Phone/Private/Fixed2.png) · [427 restart](file:///F:/HOTR_BuildTemp/Release426QA/Phone/Private/Repeat4272.png)

## Fix for the two overlapping prompts

Home became interactive while the launch cover was present. Daily Gift could prepare its automatic offer there. Continue waited for the cover to go away, then restored the board under the gift. The [updated check](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/DailyGiftPage.cs) defers an automatic offer when a saved Continue is awaiting a choice or has already been purchased. It also checks server readiness and pending restoration for server sessions. The gift remains eligible when the player returns to idle Home.

The new [Play Mode test](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/DailyGiftLaunchVerification.cs) failed on 426 at the first saved checkpoint check. All [77 checks](GiftRegression.json) passed after the change. Because the phone's daily reward had already been recorded, a separate in-memory profile used the Level 176 board with an unclaimed, eligible gift. All [seven restoration checks](Restoration.json) passed. The [rendered test screen](Restored176.png) shows Continue alone. The isolated test used a new wallet. Live server recovery remains unverified.

## Gameplay and package

- Both the updated QA and pre-IL2CPP Android assemblies replayed [all 500 levels](Campaign.json) in order with the [same winning inputs](../Release426/VerifiedRoutes.zip). Each passed 7,514 commands including 2,133 power-up pairs, 7,236 swap timing comparisons, 840 Blueprint trials and 13,340 Seeker probes with 52,225 flights.
- The [full Unity screen run and difficulty analysis](../Release426/README.md) were performed on 426. The [interactive review](../Release426/Review.html) and [42 priority levels](../Release426/Priorities.csv) still apply. The only [changed file among 2,813 staged inputs](StagedChanges.json) was DailyGiftPage.cs. The phone tests covered restoration of Level 176. The ordered run for 427 used the gameplay model.
- [Unity build](Build.json) and [source checks](Content.json) passed on F with zero reported Unity build errors or warnings. The Gradle manifest merger emitted advisory messages. The ARM64 APK is signed, non-debuggable and 16 KB aligned. All [500 packaged levels and 383 retained definitions](Player.json) and [11 artwork bindings](StoryArtwork.json) passed [verification](CheckPackage.py).
- The ZIP contains ten files, including the signed APK and five [unchanged Russian Play Mode images](../../../Release/RuStore/Upload/0.9.238-427/ScreenshotSources.json) from 426. Each archived file passed CRC and SHA-256 comparisons. Phone saves and personal screenshots are excluded.

## Startup and network risks

[LDPlayer](LDPlayer.json) ran one instance on Android 14 using two temporary guests in sequence. Both reached the prologue. Android's launch command timed out in the first guest, with an activity display time of 21,102 ms. Its launcher had crashed and taken 22,958 ms to reopen. The game process stayed alive, with no game crash or Android not-responding event in the captured events. A cold restart took 798 ms. The second fresh guest reached the activity in 2,096 ms after a 42-second settling interval. Emulator startup contention is plausible. The cause was not established. Both temporary users disappeared on exit. The owner was restored and LDPlayer closed. First-time startup on a clean physical device remains untested.

The Unity online identity call returned HTTP status 0 and an SSL connection failure on both phone launches. The app process also logged a certificate trust error. Separate [Windows](PublicEndpoints.json) and [Android emulator](LDPlayerEndpoints.json) checks of the configured service's public health and readiness endpoints timed out before an HTTP response. Both clients reached the RuStore website with HTTP 200. These observations cannot establish a common cause or a service-wide outage. Certificate validation remained enabled.

Before submission, check service availability and the certificate chain for `api.novamind-it.ru` from an independent network. Then verify online identity, account recovery and dependent services in the signed app. Live payments, ad payouts, social features and ranking were not exercised in this pass.
