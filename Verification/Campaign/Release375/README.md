# Chapter rewards on Android

The realme Note 60x ran Golden Heart 0.9.185 (374) on Android 16. Its save contained 100 clears, 148 attempts and two chapter receipts. Both recorded 1,000 coins and three of each booster. Both were marked seen. Opening Home showed the ordinary Chapter 3 screen. The old receipt records cannot distinguish a player dismissing the card from the timer dismissing it. [Phone before the fix](Phone374-Home.webp) · [Handset receipts](Phone374.json)

On a dedicated Android 14 emulator, a 50-clear player entered Home on build 374 with no Chapter 1 receipt. The app credited the reward and marked it seen without any player input. The two writes were observed 4.24 seconds apart. [Android reproduction](AndroidRegression.json)

## What changed

The progress-bar chest opens when the celebration ends and the player returns to Home. The card stays open at full visibility until the player selects **Continue** or presses Android Back. Start stays disabled while the chest is open. The profile records the player’s confirmation separately from the old timer flag. An interrupted presentation reopens from its paid receipt. On an updated save, Home also reopens the latest chest that an older build marked seen, using the amounts in that receipt. Earlier paid chapters stay settled. [Chest presentation](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestView.cs) · [Chapter reward transactions](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/ChapterCompletionRewards.cs) · [Saved receipt](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfile.cs)

## Unity Play Mode

Unity 2022.3.62f3 passed 60 checks. The tests played the final moves of levels 50 and 100, opened both chests on Home, and held them past the old timeout. They exercised early Start taps, interrupted ad dismissal, backgrounding, layout changes, reduced motion, explicit confirmation, level 51 entry and the campaign-complete notice. File-backed checks also covered both previously paid chapters, missing historical grants, a failed save and a lost commit response. [Test results](Unity.json) · [Regression tests](../ChapterCompletionReward/ChapterRewardChecks.cs) · [Level 50 chest](Unity-Level50-Reward.webp) · [Level 100 chest](Unity-Level100-Reward.webp)

## Physical Android upgrade

The realme upgraded in place from the signed build 374 to 375. Home showed the Chapter 2 reward over the canal painting. The card stayed visible for 11.9 seconds without input, a tap on the disabled level button left it open, and force-stopping and restarting the game brought the card back. The existing balance, all eight booster counts, 100 stars, 148 attempts, purchase history and two reward receipts were preserved. The card was left open for the player to confirm. [Reward on the handset](Phone375-Chapter2Reward.webp) · [After a cold restart](Phone375-AfterRestart.webp) · [Handset verification](Phone375.json)

On the Android 14 emulator, a returning 50-clear player tapped Continue on the recovered Chapter 1 reward. The wallet stayed the same and a fresh launch opened the level 51 preview. A second test used a 100-clear save with both chests unpaid. Home presented the two chapters in order. Backgrounding and force-stopping during the first chest preserved its credit. Continue confirmed the first card and Android Back confirmed the second. After a cold restart the player had exactly two grants of 1,000 coins and three of every booster. [Recovered Chapter 1](Android375-MigratedChapter1.webp) · [New Chapter 2 grant](Android375-NewChapter2.webp) · [Android results](AndroidRegression.json)

## RuStore update

Build 375 uses the production package and the existing signing certificate. The release build finished with zero errors and warnings. The package checks matched all 100 levels, 453 gameplay resources and 41 audio bindings against build 374. [Signed APK and Russian notes](../../../Release/RuStore/GOLDEN_HEART_0_9_186_375.md) · [Build result](Build.json) · [Package checks](Package.json) · [Changed runtime files and upload checksums](Submission.json)
