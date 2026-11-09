# Review 198 — Deferred purchase checks and Shop entry

## Finding

The direct-payment host called RuStore `GetPurchases` for a saved deferred purchase on Home startup and again on every Shop entry. The repeated read held the Shop service coroutine and could delay ad status even though the previous read had not found a payable result. A deferred Special card said “Check purchase status” but its button was disabled.

## Change

- Active pending purchases still recover immediately. Deferred purchases are checked automatically on Home, at most once every two minutes while Home is visible, and again after the app returns to foreground. Shop navigation alone does not repeat the deferred scan. This does not remove or settle an unresolved intent.
- A deferred Special offer now exposes an explicit “Check purchase status” action that bypasses the automatic cooldown. A Special already purchased today stays disabled.
- Home recovery is identified as a background read, so it does not block Shop navigation if the player opens Shop while the read is finishing. The current quoted RuStore price remains visible; Buy still validates the selected SKU with the provider before checkout.

## Verification

- Pinned Unity 2022.3.62f3 direct-purchase regression: **PASS, 242 checks**. New cases exercise one Home deferred read, no duplicate read from Shop or the Home cooldown, an explicit user check, no grant without confirmation, the Special check action and the daily-limit lock. Existing late-settlement, restart and idempotent-grant cases still pass. See `Verification/Evidence/Review198/DirectPurchase132.json`.
- Signed, non-development Android sandbox v237 built with **zero errors and three existing Yandex SDK warnings**. Its APK SHA-256 is `b96a210a63baad8f5a26588d48e8bfeb3812035ef58f9a08c4e1a3728914e682`; see `Verification/Evidence/Review198/Native.json`.
- Upgraded the connected realme without clearing data. Android reports `versionCode=237`. After a cold start, Shop showed the RuStore 99.00 and 399.00 RUB labels on the first entry; returning Home and reopening Shop showed the same offers and balance. See `Verification/Evidence/Review198/ShopFirst.png` and `ShopSecond.png`. The focused AndroidRuntime/Unity exception scan found no lines.

## Limits

Automatic deferred reconciliation is intentionally paused during gameplay and while other pages cover Home. The player can check a deferred Special explicitly. No payment or refund is submitted by this change. A provider result arriving after a read remains pending until the next Home check, foreground return or explicit check.

The physical-device captures demonstrate rendering and entry, not a timed provider outage. Shop's ad-status coroutine can still wait behind an in-progress recovery read; eliminating that wait requires a separate service scheduling change and network-failure test.
