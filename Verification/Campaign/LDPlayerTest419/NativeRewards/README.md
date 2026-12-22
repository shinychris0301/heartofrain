# Native reward checks for test build 419

The startup Daily Gift now waits on the Prize Wheel?s open blue-and-gold chest. Claiming continues from that pose. A claim from the calendar plays the full entrance. During both flows, the first tap commits the granted items, input stays locked during the animation, and acknowledgement returns the player to the screen that opened the reward.

Unity 2022.3.62f3 captured the following frames in desktop Play Mode at 720 ? 1600. The comparison used the live UI components and isolated profiles, then read the saved wallet and receipts after acknowledgement. The chapter comparison starts from a completed chapter with a reward awaiting presentation. [Results, original frame hashes and preview hashes](Checks.json) ? [Test, runtime and artwork source hashes](SourceHashes.json)

| Reward flow | Waiting | Open chest | Prize rising | Settled prizes | Continue prompt |
| --- | --- | --- | --- | --- | --- |
| Prize Wheel | ? | [Chest](Frames/Wheel-Chest.webp) | [200 coins rising](Frames/Wheel-Emergence.webp) | [200 coins](Frames/Wheel-Rewards.webp) | Automatic |
| Startup Daily Gift | [Waiting for a tap](Frames/DailyStartup-Waiting.webp) | [After the claim](Frames/DailyStartup-Chest.webp) | [Coins and Orb rising](Frames/DailyStartup-Emergence.webp) | [150 coins and one Orb](Frames/DailyStartup-Rewards.webp) | [Return to Home](Frames/DailyStartup-Continue.webp) |
| Calendar Daily Gift | ? | [Chest entrance](Frames/DailyCalendar-Chest.webp) | [Coins and Orb rising](Frames/DailyCalendar-Emergence.webp) | [150 coins and one Orb](Frames/DailyCalendar-Rewards.webp) | [Return to calendar](Frames/DailyCalendar-Continue.webp) |
| Chapter reward | ? | [Chest](Frames/Chapter-Chest.webp) | [Chapter items rising](Frames/Chapter-Emergence.webp) | [Four powers, four tools and coins](Frames/Chapter-Rewards.webp) | [Chapter Continue](Frames/Chapter-Continue.webp) |
| Chapter with reduced motion | ? | ? | ? | [Settled chapter reward](Frames/ChapterReduced-Rewards.webp) | Player acknowledgement |

Both chapter runs displayed 1,000 coins and three of each power and tool. The test compared each displayed sprite with the portrait registered for the board or the sprite registered for the gameplay toolbar. Reopening an unacknowledged, paid chapter reward kept the original grant.

The automatic Daily Gift passed **75 checks at 393 ? 852** and **75 at 360 ? 800**. The checks cover the waiting pose, seven days of grants, reduced motion, repeated taps and the saved wallet. [393 ? 852 waiting chest](Frames/Daily-DailyGift_Waiting.webp) ? [393 ? 852 reduced-motion Day 7](Frames/Daily-DailyGift_Day7_ReducedMotion.webp) ? [360 ? 800 waiting chest](Frames/DailyNarrow-DailyGift_Waiting.webp) ? [360 ? 800 reduced-motion Day 7](Frames/DailyNarrow-DailyGift_Day7_ReducedMotion.webp)

The calendar passed **2,884 checks** in **30 combinations of language and viewport**. The run covered the calendar layout, unavailable offers, claim retry, the one-Rocket inventory grant, and confirmation after the reward appeared. [Russian compact calendar](Frames/Calendar-Gift_ru_320x568.webp) ? [Settled calendar award](Frames/Calendar-Collection_Day1_Settled.webp)
