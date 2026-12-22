# Chapter 7 story recovery after level 300

Unity 2022.3.62f3 Play Mode settled a level 300 first clear through the local profile service and loaded Home from that save. Home opened “Yaroslav’s Open Courtyard” before paying the Chapter 6 chest. After advancing to the ending, the fixture destroyed Home and its reader, then created both again from the same file. The reader reopened on page one with the same balance. [Recovered Chapter 7 opening](Chapter7-RecoveredOpening.webp)

Closing the story cleared its saved marker. The Chapter 6 chest granted 1,000 coins and three of each starting power and tool. The wallet went from 6,250 coins to 7,250. Continue confirmed the chest once, then the campaign displayed its end-of-content notice. [Chapter 6 reward](Chapter6-RewardAfterStory.webp) and [campaign frontier](Level300-Frontier.webp)

A separate save used the previous profile format, with the story field absent and an existing paid, unconfirmed Chapter 6 receipt. Home resumed the chest directly and preserved the wallet and inventory.

The fixture used production Home and Journey components with disposable file-backed profiles. Run `HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureChapterOpeningRecovery` in a Unity batch Editor with graphics, with `HOTR_CHAPTER_TWO_CAPTURE_OUTPUT` set to a fresh capture directory on E:. [Evidence and capture hashes](Evidence.json), [native log](Unity.log.gz) and [fixture](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/SharedRewardChestPlayReview.cs)
