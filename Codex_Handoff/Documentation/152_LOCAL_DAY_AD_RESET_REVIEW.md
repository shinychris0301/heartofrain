# Review 152 — rewarded video next-local-day reset

3 November 2026. This pass used signed direct-sandbox v163 on the existing LDPlayer QA profile. It did not open RuStore checkout, change production configuration, or use a payment method.

The profile entered this pass with **2,450 coins and three completed local Yandex reward receipts**, all dated 2 November in the emulator's `America/New_York` time zone. On 3 November, Shop offered another 400-coin video instead of showing the previous day's three-claim cap. [Before](../../Verification/Evidence/Review152/ShopDay2Before.png).

After the optional-ad notice, an actual Yandex video played to completion. Closing its final screen raised the balance **2,450 → 2,850**, created exactly one additional `yandex-local` receipt, and displayed a new 9:59 cooldown. [Video](../../Verification/Evidence/Review152/AdDay2Playing.png), [after completion](../../Verification/Evidence/Review152/ShopDay2After.png). The receipt dates now group as **three on 2 November, one on 3 November** in the emulator's local time zone. [Sanitized state record](../../Verification/Evidence/Review152/DailyReset152.json).

A force-stop and restart kept **2,850 coins and four total local ad receipts**. Home showed the video as available later. A Shop Check tap during cooldown opened no new ad and changed neither the balance nor receipt count. [Restart](../../Verification/Evidence/Review152/ShopDay2Restart.png), [cooldown check](../../Verification/Evidence/Review152/CooldownCheckDay2.png).

Result: the natural next-local-day reset, completed-video credit once, cold-restart persistence, and immediate cooldown recheck are accepted on LDPlayer v163. No source change or APK rebuild was needed for this pass. Physical-device next-day behavior, true early dismissal, provider no-fill and production reward authority remain separate gates. The local direct-wallet quota is a client-side usability limit and is not fraud-resistant.
