# Chapter 3 tutorials on Android

The information cards introduce an obstacle on levels 101, 121, 141 and 145. I exhausted the move budget on each stage, declined Continue, confirmed the loss and opened the retry preview. Each loss settled once, deducted one life and gave no coins. On all four fresh attempts the information card stayed dismissed. I compared successive rendered frames with each first-entry card through the opening and confirmed the new attempt ID and move budget. [Loss and retry evidence](Android/Tutorials.json)

| Level | Card | Initial attempt | Retry | Observed retry interval |
| --- | --- | --- | --- | --- |
| 101 | Rain Coil and Volt | [First appearance](Android/Images/L101-LossTest-Introduction.webp) | [Retry opening](Android/Images/L101-Opening.webp) | 22 samples over 12.1 s |
| 121 | Seed Launcher | [First appearance](Android/Images/L121-LossTest-Introduction.webp) | [Retry opening](Android/Images/L121-Opening.webp) | 12 samples over 12.1 s |
| 141 | Kingfisher Sculpture | [First appearance](Android/Images/L141-LossTest-Introduction.webp) | [Retry opening](Android/Images/L141-Opening.webp) | 16 samples over 12.3 s |
| 145 | Jewel Locker | [First appearance](Android/Images/L145-LossTest-Introduction.webp) | [Retry opening](Android/Images/L145-Opening.webp) | 14 samples over 12.0 s |

Level 145 restarted its two guided Rocket taps on retry. The first tap used the Rocket in column 3 and the second used the Rocket in column 7. On both the original and retry attempts, I tried a different tile and the Hammer panel before each correct tap. The prompt stayed visible, and the move counter and inventory held steady. Each correct tap spent one move and the jewel goal went down. [Watch the retry on signed Android](Android/Level145-Retry.mp4) · [First attempt and guide frames](Android/Stages/L145-loss.json) · [Retry and guide frames](Android/Stages/L145-player.json)

Level 109 opens with one horizontal Rocket in the upper-left lane. Using it shortens the nine bars before ordinary play continues. The free inventory booster tutorials occur on level 12 for Hammer, level 17 for Channel Ram, level 22 for Axe and level 29 for Atlas. Chapter 3 teaches the two on-board Rockets at level 145. [Level 109 Android inputs](Android/Stages/L109-player.json) · [Campaign level definitions](../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels)

I also tested the level 145 guide in Unity with all 16 combinations of starting boosters on three seeds. All 48 cases rejected an off-target tap and a Hammer, restored the board between steps, accepted the intended second Rocket and released the guide afterward. These checks passed on both gameplay revisions. [Build 378 starter and checkpoint results](AttemptChecks.json) · [Build 379 results](../../ObstacleLayers/AttemptChecks.json)
