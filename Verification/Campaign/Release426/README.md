# Golden Heart 0.9.237 (426) · RuStore candidate

21 December 2026

**Superseded by [build 427](../Release427/README.md).** The subsequent [phone test](Phone/Startup.json) found an overlap between Daily Gift and Continue on a restored board. Use the newer candidate for device testing.

[Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.237_426.apk) · [Release ZIP](../../../Release/RuStore/Upload/0.9.237-426.zip) · [Interactive campaign review](Review.html) · [Every level](Levels.csv) · [42 priority levels](Priorities.csv) · [Device checks](Smoke.json)

**All 500 levels cleared in order.** The APK is signed and has not been submitted. Before publishing, verify a fresh install and an upgrade on a physical Android phone. One LDPlayer guest displayed an Android startup timeout. A second fresh profile and five other launches after that timeout passed. The 42 priority levels also deserve human playtesting, particularly 56, 431 and 450.

## Build and installation

- The isolated Unity 6000.3.27f1 Android release build used the F drive. It finished with zero build errors and zero warnings. The editor used for the campaign was Unity 2022.3.62f3.
- Package `com.heartoftherain.game` is ARM64, non-debuggable and 16 KB aligned. The 306,278,374-byte APK passed archive integrity and release signing checks. Its certificate matches the previous installed build.
- The APK SHA-256 is `d292828e44922868b3bab93b555a9fc5320fca0de89098a83b233839673cf7bd`. The installed APK on the single LDPlayer instance had the same digest.
- The two scenes, all 500 ordered level GUIDs and payloads, 383 legacy definitions and all 11 chapter image bindings passed inspection. Chapter 11 resolves to the supplied PNG at 941 × 1672 pixels.
- [Build](Build.json) · [Inputs](Content.json) · [Player catalog](Player.json) · [Chapter images](StoryArtwork.json) · [Installed package](Install.json)

The [release ZIP checksum](../../../Release/RuStore/Upload/0.9.237-426.zip.sha256) covers the local handoff package. Its ten files passed archive integrity and SHA-256 checks. The ZIP includes the same signed APK, [Russian release notes](../../../Release/RuStore/Upload/0.9.237-426/WhatsNew.ru.txt) and five [original Play Mode screenshots](../../../Release/RuStore/Upload/0.9.237-426/ScreenshotSources.json). Use the APK for the Android binary. Version code 426 follows local build 425. Availability in the RuStore console has not been checked.

## Gameplay changes

1. Straight Rockets now skip blank Blueprint cells before consuming a hit. Each sweep can remove one contacted pin per sheet. In the reconstructed Level 455 case with the matching refill, two Rockets on row 5 leave both row-9 pins. One Rocket on row 9 leaves one pin, and a pair removes both. A Golden Seeker carrying a vertical Rocket still removes the ten remaining pins in the stacked-column test. The five-flight double Golden Seeker rule remains in place. [Row controls](Row455.json) · [Payload controls](Payload.json) · [Covered cells](SheetProbe.json)
2. The swap animation worker now retains level identity, chapter rule versions and detached Blueprint geometry across both handoffs. The previous run reported 744 timing differences. This run compared 7,236 eligible swaps and found zero differences in phase timing, falling pieces, newly created pieces, collections, tracks, petals and winter events. The winning inputs differ between builds on some Blueprint stages.
3. No move limits, board definitions, reward amounts or booster prices were changed for this update. The two gameplay edits are in [ChapterNineObstacleRules.cs](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineObstacleRules.cs) and [PlaybackPreparationJob79.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs).

## Campaign evidence

The automated Unity Play Mode run exercised the live gameplay screen using a separate save. It verified a win, reward settlement, reloading and duplicate-claim protection before advancing. There were 7,514 accepted inputs, 2,133 power-up pairs, 42,386 playback phases, 500 first clears, 500 stars and ten chapter chests. Level 500 used all 18 moves and yielded 605 reward coins. No paid continues or selected starting boosters were used in the ordered run. The four free tool lessons and 26 guided inputs on 19 stages were checked.

The same moves ran against the QA assembly and the unstripped Unity Android player assembly used for IL2CPP compilation. Their ordered outcomes matched after checking each input and restoring checkpoints. All 500 opening frames were captured, checked for blank or missing-shader screens, and found to be distinct. The interactive report links to the original frames in the [local test workspace](file:///F:/HOTR_BuildTemp/Release426QA/ScreenRun/Openings/). Keep [review-data.js](review-data.js) beside [Review.html](Review.html).

The ordered run accelerated most playback and omitted normal introduction cards, hints and terminal presentation. It used the real profile service for progression. Levels 15 and 120 had test-runner timeouts. Both passed on retry with unchanged inputs and saved progression. A later trace at 143 showed focus loss opening the pause menu. The runner resumed from that menu. The earlier two interruptions lacked this diagnostic, so their exact cause is unconfirmed.

| Check | Result |
| --- | --- |
| [Obstacle families](Families.csv) | Gameplay events confirmed for all 30 families in the opening obstacle lists. Separate tests covered overlays and generators. |
| [Seeker probes](Seeker.json) | 13,340 controlled activations and 52,225 flights across the campaign. No eligible priority target was skipped under the tested rules. |
| Blueprint contacts | 840 attempts on 14 stages. Of 398 pin removals in straight Rocket steps, 10 outside the lane coincided with Blossom Reel sweeps on the exact cells and one with a Storm Bell strike on the same sheet. No unexplained off-lane removals remained. |
| [Level 455](Review.html#level-455) | Won in 14 of 23 moves with five power-up pairs. The ordinary strategies won 11 of 60 runs. Floor coverage remained in all 49 losses. |
| [First-clear records](Campaign.json) | All 500 wins matched the packaged level definitions, move costs, saved state and playback counts. |

## Difficulty

Two automated strategies, one prioritizing objectives and one prioritizing combinations, played the same 30 seeds per level. They won 8,394 of the initial 30,000 attempts. Another 16,600 attempts tested the 83 stages with no initial wins. Of these, 41 produced a win on the extra seeds and 42 remained at zero wins in 260 attempts. The 46,600 attempts included 950,614 player commands and 117,593 power-up pairs, with no simulation exceptions. These results measure the strategies and cannot predict a human player's actual success rate.

The Unity run used visible-board winners on 417 stages and look-ahead search on 83. Search can inspect future refills. A winning route proves the tested board is solvable. It leaves questions about difficulty across random seeds. On 56 the floor objective remained in all 260 losses, on 431 the sword objective remained in all 260, and on 450 snow remained in all 260. Their verified solutions had one, zero and two moves left respectively.

[Chapter results](Chapters.csv) · [Ordered inputs](VerifiedRoutes.zip) · [Route digest](VerifiedSummary.json) · [Report browser checks](Browser.json)

## Android device checks and limits

One LDPlayer instance ran Android 14 at 900 × 1600. The installed package updated the shared Android app code from version 337. The owner screen showed Level 9. The existing reward prompt was left untouched. Two temporary Android profiles were used in sequence inside this emulator. Android removed them on exit. The emulator was returned to its owner and closed.

- The first temporary profile was still initializing when the app started. Android reported a bind timeout and recorded 42,978 ms to display the activity. Three other Android processes also reported timeouts around this startup. Selecting Wait recovered the game without a process restart. This is consistent with emulator contention, though the underlying cause remains unconfirmed.
- The next six activity launches took 736–4,131 ms, including 3,113 ms on another fresh profile after the launcher was ready. These are Android activity timings. They exclude later loading within the game. No app crash event appeared in the captured logs.
- The walkthrough covered language and music controls, all three first-start lessons, blocked invalid input, tutorial recovery after restart, skip behavior, a Level 1 touchscreen win in 13 moves, Level 2 unlock and persistence of the 50-coin award. It also checked the chapter book, shop navigation, settings and hints across a restart.
- Backgrounding and returning preserved the board. Force-stopping a normal unfinished attempt returned to home and cost one life under [the existing rule](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfile.cs#L242). A second restart did not charge another life. The two starting boosts and one use each of Hammer, Axe, Ram and Atlas were accounted for exactly once.
- Physical phone startup, real purchases, ad payouts, online accounts and ranking services were outside the verified scope. The one full touchscreen win is separate from the complete automated Play Mode run.

[Startup warning](file:///F:/HOTR_BuildTemp/Release426QA/Device/GuestBootCheck.png) · [Fresh retest](file:///F:/HOTR_BuildTemp/Release426QA/Device/FreshOpened.png) · [Win](file:///F:/HOTR_BuildTemp/Release426QA/Device/L1Victory.png) · [Restored home](file:///F:/HOTR_BuildTemp/Release426QA/Device/Cold2.png) · [Inventory](file:///F:/HOTR_BuildTemp/Release426QA/Device/Inventory.png)

The evidence scripts are [RunChecks.py](RunChecks.py), [CheckPackage.py](CheckPackage.py) and [CollectResults.py](CollectResults.py). The workspace retains the actual [Unity runner](file:///F:/HOTR_BuildTemp/Release426QA/QA/Assets/HeartOfTheRain/Verification/Editor/GameplayPass.cs), the [500 receipts](file:///F:/HOTR_BuildTemp/Release426QA/ScreenRun/Receipts/) and the [device captures](file:///F:/HOTR_BuildTemp/Release426QA/Device/). These automated checks cover the tested builds and gestures. They do not establish that every device, service or playthrough will be error-free.

