# Review 208 — production ads, unlimited video rewards, sandbox payments

## Scope and release state

The owner reported that the RuStore production listing is live. The listing at
`https://www.rustore.ru/catalog/app/com.heartoftherain.game` responded, and the
connected phone's RuStore app showed **Open**. This does not prove that the
phone downloaded the newest public APK: it already had a signed test build.
Version 247 below is a separately installed, signed sandbox review build, not
a RuStore-published update.

## Changes

- Shop rewarded video remains opt-in and grants 400 coins for each completed
  video. The local wallet policy and backend ad configuration now use no daily
  count limit and no post-claim cooldown. A repeated callback for the same
  reward ID still cannot grant twice.
- Shop copy in all five locales describes the per-video reward instead of a
  three-per-day quota. The backend parser accepts both the old capped policy
  and the new unlimited policy for compatibility. Old database snapshot
  fields retain their required values; current-version API responses report
  the effective `0` limit and `0` cooldown.
- The production Yandex placement IDs remain `R-M-20291714-1` (rewarded) and
  `R-M-20291714-2` (interstitial). Development-only demo placements remain
  build-gated. No interstitial frequency or gameplay rule changed.

## Verification

- Unity 2022 Editor: local rewarded-policy verification passed 19 checks;
  parser passed 144; Shop UI/layout passed 736 across 15 layouts. Direct
  purchase simulation passed 250 checks. These are Editor tests.
- Backend: `python -B -m unittest tests.test_newads -q` passed 48 tests,
  including five distinct same-second claims, idempotent retry and restart.
- Signed Unity 6 Android v247: `PASS_DIRECT_SANDBOX137`, zero build errors or
  warnings, non-development, sandbox Pay enabled. APK SHA-256
  `1bb8d29ee5c9e749c5d14751fe2f07d872c905ef5fae0aadc9edb327560a4c71`.
  LDPlayer and the connected realme show the new Russian Shop text without
  overflow. Realme wallet 2,750 survived the in-place v246→v247 upgrade. Two
  immediately consecutive completed videos moved the realme wallet
  2,750→3,550 (+800); the Watch button was ready again immediately. A third
  v247 video on that same day moved it to 3,950, making four same-day videos
  when the earlier v246 claim is included. Force-stop/relaunch retained 3,950,
  and Shop still offered another video immediately.
- On realme v246 before the upgrade, the owner watched a real advertiser
  rewarded creative; Shop balance moved 1,250→1,650, exactly +400. The owner
  also saw a real advertiser interstitial before Level 1. This confirms
  visible commercial creatives and the rewarded wallet change on that device;
  it is not a provider revenue/impression audit.
- On realme v246 with RuStore's **Test purchase** label, the official Test Bank
  completed a 99 ₽ `hotr_coins_1000` SBP sandbox payment. Wallet moved
  1,750→2,750 once and remained 2,750 after force-stop/relaunch. A second
  checkout was cancelled: no grant. A Test Bank **Return an error** checkout
  failed: no grant, and a status retry returned the offer to purchasable state.
  The wallet remained 2,750. Screenshots are in
  `Verification/Evidence/Review208/`.

## Open acceptance

- The physical fourth same-day claim and immediate repeat eligibility pass.
  Additional devices, long-duration availability and ad fill are not implied
  by this one-phone result.
- The backend ad route remains disabled in `Backend/config/ads.json`; the
  current game grants through the local SDK completion callback. Without a
  provider-authenticated reward receipt, modified clients could fabricate
  distinct completions. A production server-backed unlimited policy needs a
  trusted provider completion source before enabling that backend route.
- No completed-purchase refund was performed. Pay SDK 11.1.0 exposes
  `CancelTwoStepPurchase` for a held, unconfirmed two-step purchase; it does
  not expose the suggested `DeletePurchase` for the completed one-step SBP
  transaction. The Console test-payment history has shown **Failed to load
  test payments** on both phone and desktop. A refund/status-reversal device
  test needs RuStore Console or provider support to refund a sandbox payment.
  The unsent support request is `Release/RuStore/TEST_PAYMENT_HISTORY_SUPPORT_DRAFT.md`.
- This review exercised one coin SKU on the current phone. Review 163 earlier
  exercised all 12 sandbox products; Review 208 does not repeat that matrix.

Official references: [RuStore Pay Unity 11.1.0](https://www.rustore.ru/help/en/sdk/pay/unity/11-1-0),
[RuStore payment management](https://www.rustore.ru/help/en/developers/monetization/manage-payments),
[Yandex rewarded ads](https://ads.yandex.com/helpcenter/en/dev/unity/rewarded).
