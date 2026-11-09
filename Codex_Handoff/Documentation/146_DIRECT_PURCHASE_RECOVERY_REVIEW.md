# Review 146 — direct RuStore purchase recovery

2 November 2026. The owner approved the next purchase-verification priority. The connected realme retained its existing profile (Level 13, 2,750 coins) during signed APK upgrades through versionCode 158. No payment was submitted in this review.

## Finding and change

Closing a RuStore payment sheet does not prove the order failed. The previous sandbox-only “I did not pay — reset test” path could mark an unknown order terminal after an empty purchase-list read. That could lose a payment that settled later. It also made a second provider call after “Check purchase status”; this second call failed on the phone and left the player in the same modal.

The direct-purchase ledger now has a durable `Deferred` phase. A successful status check with no matching purchase, or a bound `INVOICE_CREATED` observation, permits “Continue shopping” without another provider call. Shop's automatic check offers that action immediately; on success it closes the offer modal and returns to the list. The original order, payload, and optional purchase locator remain in the profile. Home and Shop reconcile deferred orders on later visits and credit a late `CONFIRMED` purchase exactly once before acknowledgement. An unresolved daily Special blocks only that same Special for the same local day; other offers remain available. Confirmed, held, mismatched, and provider-read-failure paths cannot be deferred by this control.

Changed runtime files: `PlayerProfile.cs`, `DirectPurchaseLedger.cs`, `DirectPurchaseCoordinator.cs`, `DirectShopCheckoutHost132.cs`, `ShopCheckoutUi86.cs`, and `ShopPage.cs`. The isolated signed-build scripts and native transaction verification were updated for versionCode 158. No backend payment route or credentials were added.

## Verification

- Native Unity Editor transaction suite: **190 PASS** in `Verification/Evidence/Review146/DirectPurchaseNative158.json`. This includes all 12 baked grants using a fake provider, duplicate callbacks, delayed settlement after a newer purchase, a file-backed restart, daily Special protection, acknowledgement retry, and provider failure. These are model/adapter simulations, not 12 real RuStore payments.
- Signed non-debug Android v158: zero build errors, three warnings in Yandex dummy ad-loader classes, SHA-256 `6af5c9eac4fe2cc2d7aa17451d5879a590f4adeba6fccc4a1145b81650718687`. Build receipt: `Verification/Evidence/Review146/AndroidBuild158.json`. Installed over v157 on connected realme `0O65604F32201CFE`; `dumpsys package` reports versionCode 158. App data and 2,750-coin wallet were retained.
- On device, cancelled Wellkeeper, Village and 1,000-coin checkout sheets did not credit coins. Reopening Shop after the 1,000-coin cancellation offered “Continue shopping” automatically; tapping it closed the modal and displayed the Shop list with the wallet still at 2,750. See `Verification/Evidence/Review146/PhoneV158Reopen.png`, `PhoneV158ListAfterDefer.png`, and `PhoneFinal158.png`. Village Treasury remained purchasable at RuStore's formatted `399.00 руб.`; the unresolved Wellkeeper Special stayed blocked for that local day.

## Open release gate

The realme still opens a normal live RuStore sheet (“Buy for 99 ₽”) without the required “Тестовая покупка” label, despite the owner's confirmation that test mode is ON for VK ID 200006728028. RuStore explicitly says an unlabelled sheet is a live purchase; this review closed it before payment. Thus successful, failed, duplicate, and restart **provider sandbox** scenarios across all 12 products are not yet accepted on the device. Verify the Console application/tester binding with RuStore support if the label remains absent after propagation and app restart. Do not use a real card to substitute for the sandbox test.

A redacted support request is prepared at `Release/RuStore/TEST_MODE_SUPPORT146.md`; it has not been sent.

The local direct-purchase profile still does not provide cross-device restoration or server-authoritative fraud/refund handling. The separate server-managed game path has its own release gates. The three Yandex dummy warnings are pre-existing package warnings; they did not block this Android build.
