# RuStore direct payment sandbox — device review

## Build and scope

The user's RuStore Console first version is approved. The first attempt used a phone signed out of RuStore; the owner then signed into that phone with VK ID `200006728028` and confirmed that Test mode is ON for that ID. The Android candidate uses the direct RuStore Pay path, with the first-moderation checkout path kept separate. The candidate is an isolated Unity 6 build from the approved release baseline; the checked-in Unity project is not upgraded by this build.

The signed, non-debug Android candidate version 137 was installed in place on the connected realme phone (`com.heartoftherain.game`). It retained the existing player level, coins, and lives. Its signing certificate matched the previous release certificate. The local direct payment verification passed 84 deterministic checks, covering catalog matching, grants, duplicate callbacks, restart recovery, terminal statuses, and acknowledgements. These are simulated provider responses, not a successful RuStore payment.

The corrected version 138 built successfully with zero build errors and three warnings. Its APK is `Release/RuStore/Builds/HeartOfTheRain_DirectSandbox138.apk`, SHA-256 `8da7d9c10d3c3618c7f6bd9a313580fe23fe19c3ac6f8dc462ac789154dfa277`. Android metadata reports version code 138, minimum API 26 and target API 36. `apksigner` reports release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`.
The phone temporarily disconnected, then ADB recovered. Version 138 was installed in place and launched with the existing Home progress. Its Shop displayed SDK-formatted 99.00 RUB for the 1,000-coin product. The earlier cancelled attempt remained pending after an explicit status check, with no new grant. That is the expected conservative behavior when the SDK provides no purchase ID and its purchase list has no matching paid/confirmed order, but it prevents further tests on the same local profile.
The three build-summary warnings are IL2CPP reports that large methods were split into separate C++ files (`M07.ReviewPlan.Build`, `M46.ReviewPlan.Build`, and `JourneyText` initialization). The import log also includes obsolete Editor API warnings and unused fields in the Yandex dummy clients; none prevented the APK build.
Machine-readable [build receipt](../../Verification/Evidence/DirectPay137/Build138.json) and [84-check direct payment result](../../Verification/Evidence/DirectPay137/DirectChecks.json) are retained with the review.

## Actual RuStore device observations

| Check | Result |
| --- | --- |
| RuStore installed | Version 1.113.0.3 |
| Product discovery | The Shop displayed SDK-formatted RUB prices for coin, Mega, and Special items inspected on the phone. |
| Payment sheet launch | The 1,000-coin product opened the RuStore payment sheet. |
| Sandbox marker | **Absent** on the first attempt. No payment was confirmed. |
| RuStore account | RuStore's Profile page displayed “Sign in to rate and purchase apps.” The tester was signed out on this phone. |
| Cancellation | Backing out left the purchase outcome pending for provider-status reconciliation; the wallet stayed unchanged. |

Device captures: [first payment sheet without a test marker](../../Verification/Evidence/DirectPay137/FirstSheetNoTestMarker.png) and [RuStore signed-out profile](../../Verification/Evidence/DirectPay137/RuStoreSignedOut.png). These contain no account credentials or payment token.

RuStore treats a closed payment sheet as an unknown outcome and recommends checking the purchase status. The pending intent must not be cleared merely because the sheet closed. Version 138 corrects the direct UI copy to tell testers to check for RuStore's own **Test purchase** marker and labels the pending action **Check purchase status**.

Version 139 adds an explicit **sandbox-only** reset for a cancelled attempt with no purchase ID. The tester must first tap Check purchase status; after a fresh successful provider purchase-list read finds no matching paid or confirmed purchase, a second, clearly labelled action can retain the old intent as a terminal test record without crediting anything. The production build cannot call this reset. This is a development aid for the known uncharged first attempt, not a general proof that an unknown production payment can safely be discarded.

## Versions 140 and 141: recovery and signed-in device check

Version 140 added a RuStore authorization check before product availability and before dispatch. A definite authorization or preflight failure now closes the unsent intent rather than leaving it as an unknown payment. Its local verification passed 100 simulated checks. The signed APK installed over version 139 on the realme phone, but the previously cancelled intent still blocked a new checkout.

Version 141 extends the **sandbox-only** reset to a known purchase locator when the tester explicitly says no payment was made. It requires a fresh successful `GetPurchases` read and refuses reset if any returned purchase matches the frozen order ID or developer payload, including a purchase that predates sandbox mode. The production path cannot invoke this reset. The local APK is `Release/RuStore/Builds/HeartOfTheRain_DirectSandbox141.apk`. The [141 build receipt](../../Verification/Evidence/DirectPay137/Build141.json) reports a signed, non-debug Android APK (`com.heartoftherain.game`, version code 141, min API 26, target API 36), zero build errors and three existing IL2CPP large-method warnings. APK SHA-256: `a7a8063af6e03869d55ec8f39dd1f8176eecf1a0b8a6bd33fa46374beb32547a`. The release signing certificate SHA-256 remains `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. The [141 local verification](../../Verification/Evidence/DirectPay137/DirectChecks141.json) passed 108 deterministic checks using simulated provider replies, including known unpaid locator recovery and protection against a matching earlier live purchase.

Version 141 was installed in place on the connected realme phone. The level and wallet persisted. RuStore product discovery returned the formatted `99.00 руб.` price for 1,000 coins. An explicit status check offered the sandbox-only reset for the known uncharged attempt. A fresh provider purchase-list read allowed that reset, and the wallet stayed at **1,150 coins**. [Recovery capture](../../Verification/Evidence/DirectPay137/UnpaidRecovery141.png).

The owner confirmed that RuStore is signed in with tester VK ID `200006728028` and that Test mode is ON for that ID. Despite this, the actual RuStore payment sheet for the 1,000-coin product showed **`Buy for 99 ₽` without `Тестовая покупка`**. This was reproduced after force-stopping and relaunching both RuStore and the game. Both sheets were closed before confirmation; each pending test intent was reconciled without a grant. The wallet remained at **1,150 coins**. [Sheet capture](../../Verification/Evidence/DirectPay137/Sheet141NoTestMarker.png) and [final wallet capture](../../Verification/Evidence/DirectPay137/WalletAfterCancelled141.png). No real-money payment was made.

RuStore's [sandbox testing instructions](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay) explicitly say that a sheet without `Тестовая покупка` is a live purchase. This is an **external sandbox gate**, not a successful payment test. The app uses Console application ID `2063777840` and package `com.heartoftherain.game`; confirm that the tester switch is ON for this same app and that the phone's RuStore account is the same VK ID. RuStore notes that changes can take several minutes or require an app restart; both apps were restarted in this check. If the marker remains absent after the Console/account check, raise the captured sheet with RuStore support before running any purchase scenarios.

When the sheet visibly identifies a test purchase, run success, failure, cancellation, app-kill recovery, acknowledgement and duplicate-delivery checks on the real device. Verify each enabled product's exact grant and price. The nine repeatable products can be tested; the three one-time Special products remain disabled pending their Console type and restoration policy. Local simulated tests do not establish provider delivery or refund behavior. Do not submit this isolated sandbox APK as a production release.

References: [RuStore test-mode setup](https://www.rustore.ru/help/en/developers/monetization/sandbox/enable-test-mode), [RuStore sandbox payment testing](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay), and [Unity Pay SDK](https://www.rustore.ru/help/en/sdk/pay/unity/11-1-0).
