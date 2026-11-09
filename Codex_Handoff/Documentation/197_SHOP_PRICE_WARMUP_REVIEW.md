# Review 197 — Shop price discovery after cold start

## Finding

On the signed Android build, Shop could show “Магазин недоступен” for several seconds even though RuStore prices subsequently appeared. A saved deferred purchase caused Home catalog preloading to skip indefinitely. The deferred purchase still needs independent recovery, but its presence does not prevent reading product information.

## Changes

- Home starts an asynchronous RuStore catalog read after the local profile is ready. The Shop reuses a successful quote from this process for up to 120 seconds. Purchase confirmation still obtains and validates a fresh quote for the selected SKU before opening checkout; price mismatches cannot dispatch a purchase or change the wallet.
- Recovery runs before preloading. After it settles, preloading may proceed even if a deferred record remains. An active pending purchase and a busy purchase flow still prevent preloading.
- While a catalog read is in progress, offer labels say “Проверяем цены RuStore…” instead of falsely saying the store is unavailable. A genuine read failure retains the unavailable state.

## Verification

- Pinned Unity 2022.3.62f3 direct-purchase regression: **PASS, 235 checks**, including changed-price rejection, loading versus unavailable text, pending-recovery status, duplicate grant and restart recovery. See `Verification/Evidence/Review197/DirectPurchase132Final.json`.
- The isolated Unity 6 signed Android build had zero errors and three existing Yandex SDK warnings. In diagnostic v235 on a realme, the saved deferred record initially made recovery busy at 8.8 seconds; preloading then began at 13.1 seconds, succeeded at 14.0 seconds, and Shop opened with a fresh catalog and displayed RuStore prices at 43.5 seconds. See `Verification/Evidence/Review197/CatalogTiming.txt` and `ShopFixed.png`.
- The diagnostic logging exists only in the isolated test build. The production source and final signed build contain no catalog diagnostic markers.
- Final signed sandbox **v236** built with zero errors and the same three Yandex SDK warnings, was installed over v235 without clearing app data, and showed 99.00 ₽ and 399.00 ₽ on the first Shop view after an 18-second cold launch. Focused AndroidRuntime/Unity error lines: zero. See `Verification/Evidence/Review197/FinalShop.png` and `Native.json`. This was a display and recovery-order check; no checkout was opened.

## Limits

RuStore response time can still outlast a quick first visit to Shop; the page remains navigable and labels identify price checking until the provider responds. No payment was submitted in this review. The saved deferred test purchase was left intact for separate reconciliation.

Automatic approval review blocked deletion of the superseded v231–v235 test APKs and intermediate captures (“blocked by policy”); they remain on disk. The final v236 APK and curated evidence are retained.
