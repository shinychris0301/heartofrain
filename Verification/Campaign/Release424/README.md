# Golden Heart 0.9.235 (424) on LDPlayer

[Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.235_424.apk) · [Local RuStore packet](../../../Release/RuStore/Upload/0.9.235-424.zip) · [Loading screen captured in LDPlayer](Android/ApprovedLoading.webp) · [375-screen gallery](Gallery.html) · [Test summary](Summary.json)

On 14 December 2026 one LDPlayer instance completed 15 menu and reward sections and 16 selected gameplay sessions. The sessions included 19 power-up combinations and six first clears. No Unity error, fatal exception or fatal signal appeared in the app's Android error log. The emulator logged graphics-driver and SDK messages. Online identity timed out, so live ranking and Teams data remain unverified.

The emulator retains build 424. After testing, all 30 temporary profiles were removed. The original profile, backup, ledger files and preferences matched the protected baseline byte for byte. The app was left closed and LDPlayer was shut down. [Restoration](OriginalRestored.json) · [Final installation and guest state](PostTest.json)

The approved winter illustration is the only changed file among the 2,687 staged game inputs compared with 423. The version fields in [ProjectSettings.asset](../../../Unity/ProjectSettings/ProjectSettings.asset) and [BuildCampaignUpdate.py](../../../Release/RuStore/BuildCampaignUpdate.py) identify this release. The board definitions, rules, save format and store configuration remain unchanged.

## Installed artwork

The signed launch scene references the 941 × 1672 texture. Its decoded RGB pixels match the approved file. The LDPlayer screenshot shows Daria, Peter and Fevronia beneath the title, clear of the progress indicator. On the 900 × 1600 screen the face region had a mean absolute difference of 0.597 per channel from the approved artwork, compared with 46.284 from the previous asset on a 0–255 scale. This comparison uses equally resized crops. [Measurement](Loading.json) · [Character reference review](../LoadingPortraitQuality/README.md)

## Packaging and update

The Android release projection exported Unity 6000.3.27f1 data. Gradle could not fetch the two Tracer 1.2.2 modules during its release lint model task. Recovery combined the fresh Unity payload and libraries with the verified Android application layer from build 423. All 1,323 retained Android entries matched 423. Only the version name and code changed in its binary manifest. The recovered APK passed the v2 and v3 signature checks, signing certificate comparison, arm64 library alignment and 16 KiB ZIP alignment. The Gradle export was removed after hashing the APK. [Build](Build.json) · [Packaging recovery](AndroidPackageRecovery.json) · [Independent package audit](PackageAudit.json)

The package audit checked every level, 383 compatibility definitions for older saved games, the launch and first-start scenes, the controls, the 16 new obstacle resources and [nine story illustrations](StoryArtwork.json). The local [RuStore archive](RuStorePacket.json) includes the signed APK, updated Russian notes, checksums and five existing Russian Unity GameplayScreen captures. The matching level definitions were verified against 424. Nothing was submitted to RuStore. Console availability of version code 424 remains unverified.

LDPlayer slot 1 was the sole running emulator. The existing installation upgraded from 0.9.233 (422) without an uninstall or a data reset. The installed base APK and the release file have the same SHA-256, `d00c641a288c9f0c1ec72ce778dc71f67842b5dbd5eb8a2c48827b77d5e7907d`. All five profile and ledger files plus the preferences matched before the first launch. [Installation](Install.json)

## First launch

The signed release ran with temporary profiles and ordinary Android touch input. The first-start language menu and music switch worked. An unrelated swipe and an early Continue left the Match lesson unsolved. A restart during the Rocket lesson restored that step. Completing Match, Rocket and Clear opened the level 1 preview without charging inventory, balance or lives. Relaunch returned to Home. [Practice checks](Onboarding.json) · [Resumed Rocket lesson](Android/Intro-RocketResumed.webp) · [Level 1 preview](Android/Intro-Level1.webp) · [Returning Home](Android/Intro-ReturnHome.webp)

## Screen and reward checks

The menu tour and the additional coin tests passed all 15 local sections. Their 233 assertions include screen recognition and safety checks. The local profile showed chapter 4, 150 completed levels and 150 stars. Settings, Help, inventory, language selection in all five locales, the Journey reader, all five Home tabs, Rain Cup practice, the Shop carousel and scrolling offers were exercised. The [Shop bundle](Android/Tour-ShopOffer.webp) showed the 2,000 coins and all eight item quantities. [Profile](Android/Tour-profile.json) · [Settings](Android/Tour-settings.json) · [Languages](Android/Tour-languages.json) · [Shop](Android/Tour-shop.json)

| Action on a disposable profile | Observed outcome |
| --- | --- |
| [Collect Daily Gift and restart](Android/Tour-gift.json) | One Rocket. No duplicate claim on relaunch. |
| [Spin for free, then for 100 coins](Android/Extras-wheel.json) | The pointer and wallet agreed. Awards of 150 and 500 coins brought the initial 1,500 to 2,050 after the spin cost. |
| [Refill from zero](Android/Extras-refill.json) | 900 coins restored 5/5 lives. The 600 remaining coins and full lives persisted. |
| [Cancel and reopen the Hammer offer](Android/Extras-hammer.json) | Cancel kept the board and balance. Buying one Hammer cost 300 coins. The unspent item survived a quit and restart. |
| [Read chapter 7](Chapter7.json) and [chapter 8](Chapter8.json) | Simulated saves after levels 300 and 350 opened both story pages and their chapter rewards, followed by previews of levels 301 and 351. |
| [Interrupt the final reward](Chapter9.json) | A profile with 400 clears opened chapter 9. Restarting before confirmation restored the chest. The wallet received 1,000 coins and three of each starter and tool once. [The campaign limit](Android/Chapter9Frontier.webp) prevented an attempt at 401. |

### Online limits

LDPlayer recorded [identity request timeouts](Network.json). [Leaderboard and Teams](Android/Tour-community.json) opened, including Team Quest and the ranking tab, but the availability notice remained after [Retry](Android/Tour-TeamRankingRetry.webp). The shortcut preserves the last Teams view. Local progress and the wallet stayed unchanged. The separate RuStore certificate-manager messages do not establish the cause of the identity timeout. No trust settings were changed.

These local checks do not verify server availability, social activity, account sign-in, real checkout, ad delivery or external links. The Shop showed the RuStore sign-in notice.

## Physical phone installation

On 15 December 2026 the realme Note 60x running Android 16 upgraded from 423 to 424 in place. The installed APK hash matched the signed release. All six save and ledger files remained byte-identical, with progress at level 169 and no unfinished attempts. The app was left closed for testing. [Phone receipt](Phone/Installed.json)

## Touchscreen gameplay

The tests used the installed release, one LDPlayer guest and staged local saves. A separate board model suggested moves from each attempt's seed. The test sent Android taps and swipes and checked the visible counter, sampled tile colors and saved outcomes. Combination names are inferred from the executed inputs and the board model. These cases are separate from the earlier continuous campaign playthrough.

| Levels | Device observation |
| --- | --- |
| [12](Gameplay/L012/Result.json), [17](Gameplay/L017/Result.json), [22](Gameplay/L022/Result.json), [29](Gameplay/L029/Result.json) | Hammer, Ram, Axe and Atlas lessons preserved stock and moves. The next ordinary move cost one. |
| [30](Gameplay/L030/Result.json), [51](Gameplay/L051/Result.json), [52](Gameplay/L052/Result.json), [145](Gameplay/L145/Result.json) | Laser and Mill Cart prompts accepted their required swaps. The Locker lesson blocked the [wrong Rocket](Gameplay/L145/WrongRocketBlocked.webp), accepted both highlighted Rockets and allowed free play. |
| [31](Gameplay/L031/Result.json) | Cleared in five moves including a Bomb and Rocket combination. Home advanced to 32 and the first-clear reward settled once. |
| [251](Gameplay/L251/Result.json) | Selected all four starting items. A Bomb and Rocket combination used one move, then all four tools consumed one each without charging moves. Returning from Android Home paused the game. The same board resumed with 24 moves. Both audio controls toggled and restored. Cancel kept the attempt active. Confirmed exit charged one life and showed Retry. |
| [301](Gameplay/L301/Result.json), [305](Gameplay/L305/Result.json), [351](Gameplay/L351/Result.json) | First clears in seven, eight and eight moves. Captures show [Crowned Guardian fragments](Gameplay/L301/Turn04Motion4.webp), [the Rose Jewel Case and Seekers](Gameplay/L305/Turn04Motion2.webp) and [Storm Bell shutters](Gameplay/L351/Turn02Motion4.webp). |
| [363](Gameplay/L363/Result.json) | The Mill Cart, Syrup Jar and floor sequence finished with seven moves left. All five goals reached zero and Home advanced to 364. |
| [370](Gameplay/L370/Result.json) | The [closed vault](Gameplay/L370/Turn07.webp) revealed [18 Knights, 17 coins and a Rain Coil](Gameplay/L370/Combo10Before.webp). Six power combinations helped clear the level in 16 moves. |
| [400](Gameplay/L400/Result.json) | Deliberately exhausted 16 moves. The [restored Continue offer](Gameplay/L400/ContinueRestored.webp) preserved the checkpoint. One 900-coin debit granted [five moves](Gameplay/L400/FiveExtraMoves.webp). Declining after those moves cost one life. Retry had a new seed, 16 moves and the remaining 600 coins. |

Screen comparisons initially missed a moving prologue, the last selected Teams tab, the newer gear artwork, automatic pause and the current Continue layout. Inspection and targeted reruns verified those cases using live state and updated screen references. Those changes were confined to the test tools.

## Supplementary Unity checks

Unity 2022.3.62f3 ran one automated attempt on each of the 400 authored boards. All definition hashes matched the signed APK. The check used the current GameplayScreen board surface and mask generator, validated sprite bindings and regular tile colors, followed forced tutorial inputs, and exercised 8,482 actions with 1,860 checkpoint replays. The strategy cleared 82 boards and exhausted its moves on 318, with zero model faults. This single-seed sample tests consistency. It cannot estimate a human win rate. [Per-level results](Unity/Boards/Checks.json) · [Editor verifier](Unity/Boards/Boards424.cs.txt) · [Earlier 301–400 combination and difficulty review](../ComboReview301_400/README.md)

Six additional Editor suites passed 18,393 checks covering save transactions, Shop, scripted rewarded-ad responses, local reward handling, Golden Seeker targeting and the wheel. The initial headless Shop check attempted to read pixels with rendering disabled. Running it with Direct3D 11 passed all 3,650 checks. The Shop and rewarded-ad checks used simulated responses. [Suite results](Unity/Unity2022.json) · [Shop rendering](Unity/ShopCheckout86.json)
