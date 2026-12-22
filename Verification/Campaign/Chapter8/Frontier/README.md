# Chapter 8 campaign handoff

Unity 2022.3.62f3 captured seven 720 × 1600 frames from production Home, Journey, and GameplayScreen components using disposable file-backed profiles. The encoded captures preserve the native pixels. [Capture hashes and assertions](Evidence.json) · [Unity log](Unity.log.gz)

A save with level 350 completed and still stored as its current level reopened the pending Chapter 8 story. Closing the reader granted the Chapter 7 chest once. Play opened the 78-cell level 351 with 35 moves and all five Storm Bells. The configuration hash in the saved attempt matches the current level definition. [Chapter 8 opening](Chapter8-Opening.webp) · [Chapter 7 chest](Chapter7-Reward.webp) · [Level 351 preview](Level351-Preview.webp) · [Level 351 GameplayScreen](Level351-Gameplay.webp) · [Paired reference opening](../Gallery.html#level351)

The second profile settled level 400 through the local profile service before Home started. Home opened the Chapter 9 story with the orchard illustration. Closing the reader granted one Chapter 8 chest. Home showed level 401 and displayed the campaign frontier notice without creating a level attempt. Each chest added 1,000 coins and three of each starting booster and tool. Repeated confirmation left the wallet unchanged. [Chapter 9 opening](Chapter9-Opening.webp) · [Chapter 8 chest](Chapter8-Reward.webp) · [Level 401 frontier](Level401-Frontier.webp)

The first run found that the Chapter 9 image imported as a texture while Home and Journey require a Sprite. The passing run used the corrected import settings on the original illustration and GUID. [Chapter 9 import](../../../../Unity/Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter009.jpg.meta)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/Chapter8/run_review.ps1 -Stage Frontier
```
