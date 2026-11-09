# Direct RuStore Pay retest — 2 November 2026

## Result

The signed, non-development sandbox APK `0.9.143` was installed as an update on the connected realme RMX3938. Package `com.heartoftherain.game`, versionCode 143, and release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` were verified. The APK is `Release/RuStore/Builds/HeartOfTheRain_DirectSandbox143.apk` (SHA-256 `07b35c6a4049dad72bbaba14a0d82b329a5a7babf0252e2a1395df1e17bd2c85`). It is a test build, not a publication candidate.

The existing 1,000-coin checkout had an unknown result after the payment sheet was closed. The owner confirmed it was opened and cancelled without a charge. The first sandbox reset displayed a button but did not clear the intent. The cause was a dispatched intent without a callback: recovery passed a serialized empty purchase ID to `MarkUnknown`, which treated it as an invalid ID, leaving the phase `Dispatched`. The reset routine only accepts `OutcomeUnknown`.

The coordinator now persists `Dispatched` as `OutcomeUnknown` during recovery. The ledger treats an empty purchase ID as absent. The reset button is offered only when the coordinator reports an eligible sandbox intent. Reset still requires a fresh successful `GetPurchases` read and refuses a matching paid or confirmed order. The sandbox modal shows an allowlisted failure code; production retains generic wording. No reward or wallet mutation is tied to the UI callback.

On the phone, status check then reset cleared the old cancelled intent. The Buy button returned, and the wallet remained **1,150 coins**. A new 1,000-coin sheet was opened and cancelled; status check and reset again returned Buy with the same wallet. [RuStore sheet](../../Verification/Evidence/DirectPay137/Retest143SheetNoMarker.png) · [wallet and available Buy after cancellation](../../Verification/Evidence/DirectPay137/Retest143CancelledReset.png).

The RuStore sheet still showed **Buy for 99 ₽** without **Тестовая покупка**. The payment was not confirmed. [RuStore's Pay SDK testing instructions](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay) say a sheet without that marker is a live purchase. Although the owner reports that VK ID `200006728028` is signed into RuStore and Test mode is ON, the actual sheet does not establish sandbox mode. Test-mode activation is per app and tester according to [RuStore's setup guide](https://www.rustore.ru/help/en/developers/monetization/sandbox/enable-test-mode). The Console application is `2063777840`; its tester binding or RuStore account state needs provider-side confirmation. If both are correct and the marker remains absent after waiting and restarting the apps, contact RuStore support with the redacted sheet capture.

## Coverage and remaining gate

- Native build: 0 errors, 3 pre-existing IL2CPP warnings. APK signed and installed without clearing device data. [Build receipt](../../Verification/Evidence/DirectPay137/Native143.json).
- Local transaction suite: **120 passed**. It covers all 12 configured SKUs, quote matching, duplicate callbacks, acknowledgement, crash recovery, cancellation, refund review, provider read failures, and the interrupted-dispatch reset. These are simulated SDK responses, not completed RuStore payments. [Test receipt](../../Verification/Evidence/DirectPay137/DirectChecks143.json).
- Device: product quote and 99 ₽ payment sheet for the 1,000-coin item, cancellation, recovery, reset, wallet unchanged, and progress preserved were observed. The six coin-pack prices were previously inspected on the same device and remain loaded from `GetProducts`.
- **Not yet verified:** successful or failed sandbox payment, actual grant for any of the nine enabled products, acknowledgement after provider confirmation, duplicate delivery from live callbacks, or restart during a completed payment. None can be honestly marked passed until the sheet displays **Тестовая покупка**.
- The three Special promotions remain visible but checkout-disabled pending their Console product type and one-time entitlement/restoration rules. The nine enabled items are six coin packs and three Mega offers.

Do not bypass the test-mode gate or press the live Buy button merely to complete the matrix. Once the marker is visible, execute successful, failed, cancelled, interrupted and duplicate-callback scenarios for each enabled product; compare exact wallet/inventory grants and verify one grant per purchase after restart.
