# Shared prize chest

The Prize Wheel, Daily Gift and chapter rewards use the same blue-and-gold open chest. Its flash, rays and glints accompany the prize rise. The shared renderer shows each granted item and quantity, including mixed Daily Gifts and the nine chapter reward entries. Reduced motion shows the settled prizes.

The startup Daily Gift collects on the first tap and returns to Home after the player dismisses the reveal. Calendar claims use the same reveal before returning to the calendar. The first clear of a chapter opens the next chapter’s story. After the player leaves the story, the chest appears above the dimmed Home screen and Continue acknowledges the reward.

The profile and reward services commit grants before the reveal. Chapter Continue acknowledges the paid receipt. An interrupted, unacknowledged chapter reopens with the same reward. [Shared reveal](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/RewardChestReveal.cs) · [Prize Wheel](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PrizeWheelGiftMotion.cs) · [Daily Gift](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/DailyGiftPage.cs) · [Chapter chest](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/ChapterChestView.cs)

## Unity verification

Unity 2022.3.62f3 tested a wheel spin, an automatic Daily Gift, a calendar claim, and the chapter reward in normal and reduced motion. The rendered sequence showed the open chest, the rising prizes and their final amounts. The Day 7 gift showed 150 coins and one Rainbow Orb. The chapter reward showed 1,000 coins and three of each of the eight inventory items. The test reread each profile from disk and confirmed one reward receipt. [Side-by-side animation frames](../../Evidence/SharedRewardChest20261207/Comparison.webp) · [Chapter Continue](../../Evidence/SharedRewardChest20261207/Frames/Chapter-Continue.webp) · [Native results and hashes](../../Evidence/SharedRewardChest20261207/NativeChecks.json)

A separate level 50 playthrough opened Chapter 2 directly after the win. Dismissing the reader opened the reward on the first foreground Home frame. Continue acknowledged the receipt and enabled level 51. [Unity Play Mode captures and receipt](../ChapterOpening/Level50/README.md)

The wheel retained its 2.40-second reveal and 1.45-second reduced-motion display. The launch gift passed at 393 × 852 and 360 × 800. The calendar review also covered 30 viewport and language combinations. [Timing and Daily Gift receipts](Legacy/README.md)
