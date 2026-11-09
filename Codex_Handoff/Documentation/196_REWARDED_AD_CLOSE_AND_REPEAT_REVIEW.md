# Review 196 — rewarded-ad close and repeat checks

Date: 5 November 2026 (America/New_York); the test phone was on 6 November in Asia/Vladivostok.

## Physical-device observation

Signed v230 remained installed on the realme RMX3938. Shop showed 246.2K coins and an enabled 400-coin video offer before the run. A genuine Yandex video opened. Android Back did not dismiss the video, and the top-right control opened the advertiser's detail sheet. After returning from that sheet and closing it, Shop showed 246.6K and a 9:29 cooldown. The two captured Shop states are at `Verification/Evidence/Review196/PhoneShopBefore.png` and `PhoneShopAfter.png` (720×1600). No focused `E/Unity` or `AndroidRuntime` entries appeared in the final logcat sample.

The prior successful reward was captured at 20:33 UTC on 5 November; this one was captured before 22:00 UTC on 5 November. Both fall on **6 November** in the phone's Asia/Vladivostok timezone. This is a second visible same-local-day claim, each consistent with 400 coins. The abbreviated wallet label does not independently prove the exact raw balance delta.

After the ten-minute cooldown expired, a third genuine video completed. Shop moved from 246.6K to 247K and displayed the Russian message that all three rewards for today had been received. Pressing Check produced an identical Shop capture: no new ad or visible credit. A force-stop and relaunch preserved 247K; Home showed `0/3` remaining and Shop still displayed the daily-limit message. A second Check after restart again left the Shop frame identical. The purchase-price labels were briefly unavailable while RuStore product data loaded after relaunch and returned after about five seconds. Evidence: `PhoneShopThirdCap.png` and `PhoneShopCapRestart.png`, both 720×1600. This verifies the visible same-local-day cap and restart persistence; it does not authenticate exact raw-wallet increments or establish a next-day reset.

These runs **do not** prove early-close/no-reward behavior. The provider did not expose a dismissal control before the qualifying video completed. The next-day reset remains for live testing.

## Focused transaction regression

Added `ClosedBeforeRewardAndExplicitRetry` to the existing Unity Editor rewarded-flow suite. Its scripted provider emits Shown then Closed without a reward event. The test checks cancellation with the original durable command ID, no report/claim/coins/receipt, no pending journal after restart, unchanged daily eligibility, and one explicit successful retry. Pinned Unity 2022.3.62f3 batch execution passed **30 cases / 702 checks**; report: `Verification/Evidence/Review196/Native/RewardedAdsFlow85.json`. This is model and disk-journal evidence, not a real provider early-close result.

No production gameplay, ad, wallet, economy or backend code changed. The registered package identity and existing realme profile were preserved. An isolated fresh-install test remains pending because no spare phone is currently available; the signed sandbox build guard prevents using a different package ID as equivalent commerce/ad acceptance.
