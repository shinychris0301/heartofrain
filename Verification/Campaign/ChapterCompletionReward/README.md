# Chapter Completion Reward

This report covers build 366. Build 367 updates when the chest opens, how it closes and when Start becomes available. [Current chapter transition](../ChapterRewardTiming/README.md)

Finishing level 50 or 100 earns a chest. The ordinary level reward settles with the win. When the celebration ends and Home is in the foreground, the chapter chest credits **1,000 coins** and **three of each of the eight inventory items**.

| Starting boosters | In-level tools |
| --- | --- |
| Rocket | Hammer |
| Bomb | Axe |
| Rainbow Orb | Ram |
| Golden Seeker | Atlas |

The chest on the Home progress bar opens in place. The bar shows 50 / 50 while the reward is on screen. Continue returns the bar to the player's current chapter progress. At level 100, the campaign completion notice follows the chest. Reduced motion shows the open chest and its contents immediately.

A receipt for each chapter saves alongside the coins and inventory. Closing the game during the celebration leaves the chest eligible on the next Home visit. Closing it after the deposit reopens the paid chest until the player acknowledges it. Previously completed chapters are recognized from saved progress and appear in order. [Profile transactions](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/ChapterCompletionRewards.cs) · [Home return flow](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs)

The lid uses the texture of the existing progress bar. The reveal adds the chest lining and gold underneath the moving lid and uses the game’s existing coin and inventory sprites on the reward card. The title is localized in all five supported languages. [Chest rendering](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestLid.cs) · [Reward card](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestView.cs)

## Verification

Unity 2022.3.62f3 passed 23 checks. With an isolated profile positioned before each chapter boundary, the test cleared levels 50 and 100 through the live gameplay screen and returned through their celebrations. The checks cover the closed-to-open rendering, the wallet delta, all eight quantity labels, reduced motion, rebuilding the Home layout, and the order of the level 100 notice. File-backed tests cover loss, replay, older saves, failed writes and recovery after the disk commit succeeded but its reply was lost. [Unity checks](Unity.json) · [Level 50 reward](L50-HomeChest.webp) · [Level 100 reward in Russian](L100-HomeChest.webp)

The local RuStore build is signed version 0.9.177 (366). The Android release pipeline verified the signer, manifest and 16 KB alignment. The build report records zero errors and zero warnings. [APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.177_366.apk) · [Build report](Build.json) · [Runtime and artwork hashes](ReleaseInputs.json)

On an Android 14 emulator, a build 362 save with 51 cleared levels kept its wallet during installation. Its first Home visit raised the balance from 3,800 to 4,800 coins and added three to all eight stock counts. Force-closing before Continue reopened the paid chest. A second restart after Continue showed ordinary Home with the same balance. [Android checks](Android.json) · [Reopened chest](Device/Chapter1-reopened.webp)

I then played the signed level 100 with 14 Android gestures from a fixture containing 99 earlier first-clear receipts. The victory animation played with the ordinary win settled. On return to Home, the chest raised the balance from 7,250 to 8,250 coins. Continue opened the campaign frontier notice. A separate legacy save with 100 cleared levels received both chests in order. The second chest is open on the dedicated QA emulator. [Android recording](Device/Chapter2-chest.mp4) · [Victory](Device/Level100-victory.webp) · [Open chest](Device/Chapter2-return.webp) · [Frontier notice](Device/Level100-frontier.webp)

The signed RuStore app uses the durable local wallet. The separate server-authoritative gameplay prototype requires a server-side chapter claim to support this reward.

The existing integrated campaign runner also resumed from 99 saved clears, acknowledged the outstanding Chapter 1 chest, played level 100, acknowledged its chest and reached the campaign frontier. [Integrated regression result](Integrated.json)

## Changed files

- The profile service records a chapter grant and its acknowledgement. The profile host reports pending chests to the Home flow. [Reward transactions](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/ChapterCompletionRewards.cs) · [Receipt field](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfile.cs) · [Profile host](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfileHost.cs)
- Home exposes the live progress bar, animates its painted lid and displays the localized reward. [Home page](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomePage.cs) · [Home flow](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs) · [Lid](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestLid.cs) · [Reward card](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestView.cs) · [Translations](../../../Unity/Assets/HeartOfTheRain/App/Localization/Runtime/LocaleCatalog.cs)
- The build settings identify the signed release. The Unity and Android checks exercise the feature, and the existing campaign playthrough can advance past the new reward. [Player settings](../../../Unity/ProjectSettings/ProjectSettings.asset) · [Release build](../../../Release/RuStore/BuildCampaignUpdate.py) · [Unity checks](ChapterRewardChecks.cs) · [Android checks](check_android.py) · [Campaign runner](../Integrated001_100/Run-FullApp.ps1) · [Campaign playthrough](../Integrated001_100/FullAppPlay.cs)
