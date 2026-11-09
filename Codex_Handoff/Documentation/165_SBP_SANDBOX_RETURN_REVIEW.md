# RuStore SBP sandbox return — 4 November 2026

## Device test

The connected realme RMX3938RU ran signed, non-development `com.heartoftherain.game` with the tester's RuStore account. RuStore's own Test Bank package `ru.rustore.payments.sandboxbank` version 1.0 was installed by `ru.vk.store`. The checkout visibly said **Test purchase** before either scenario. Test Bank is the official SBP sandbox simulator; no real bank or card was used. The APK manifest contains RuStore's BROWSABLE return filter, whose packaged scheme resource resolves to `heartoftherain-pay`.

1. With the Home wallet displaying 247.8K, the 1,000-coin RuStore offer opened the Faster Payments bank selection. Test Bank's **Successful payment** scenario completed and its **Back to store** button returned through RuStore to the game. The wallet displayed 248.8K before acknowledgment finished; the modal then said **Purchase confirmed**. This shows the durable grant became visible without a second Buy tap.
2. A new 1,000-coin order used Test Bank's **Return an error** scenario. Test Bank showed **Payment failed**; RuStore showed its failure page. After returning to the game, the wallet remained 248.8K. **Check purchase status** resolved the attempt without a grant.
3. That failed return exposed a presentation defect: the modal said **Store unavailable** while Buy remained available. The status mapping now renders the existing localized **Purchase not completed** message for the bound `PurchaseNotCompleted` result. The same failed SBP path was repeated on signed versionCode 181; its modal displayed **Purchase not completed** and the wallet remained 248.8K. Force-stop/relaunch kept 248.8K and Level 13.

The Home wallet is rounded, so these screenshots establish the displayed 1,000-coin change and lack of another displayed change, not a private-journal byte audit. No purchase tokens, order IDs or card details were copied into evidence.

## Changed source and verification

- `Unity/Assets/HeartOfTheRain/App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs`: map a provider-bound, terminal `PurchaseNotCompleted` to the existing localized closed-purchase message. Pending/unknown results keep their recovery presentation.
- `Unity/Assets/HeartOfTheRain/App/RuStore/Editor/DirectPurchase132Verification.cs`: regression assertion for that terminal UI state.
- Isolated Unity direct-purchase suite: **207 checks passed** (`Verification/Evidence/Review165/EditorChecks.json`).
- Signed sandbox APK: `Unity/Builds/Review165/HeartOfTheRain_DirectSandbox181.apk`, SHA-256 `253af751582bb3d6660a88bebbaff79c1215a0418f5668347c9d5c178605e442`. Build receipt records **zero errors, three recurring Yandex dummy-client warnings**. Android installed it as an in-place update, and the package reports versionCode 181.
- Selected real-device captures are in `Verification/Evidence/Review165/`.

## Remaining release gate found during review

The direct ledger can mark a receipt `RefundReview`, but normal recovery scans only active or deferred purchase intents. Once a purchase is acknowledged, there is no recurring SDK lookup of that receipt. A later RuStore refund or reversal therefore is **not detected by the current direct-only app path**. The existing unit test manually calls `MarkRefundReview`; it does not prove post-sale detection. No refund was initiated in Console in this test, and no claim of physical refund handling is made. A bounded, nonblocking audit of credited receipts and an explicit policy for already-spent virtual goods are needed before production acceptance; the app should not silently claw back a player's spendable balance.

RuStore references: [Pay SDK sandbox testing](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay) and the [official Test Bank listing](https://www.rustore.ru/catalog/app/ru.rustore.payments.sandboxbank).
