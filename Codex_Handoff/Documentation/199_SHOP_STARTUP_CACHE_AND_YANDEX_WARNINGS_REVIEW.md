# Review 199 — Shop startup catalog and Yandex compiler warnings

## Change

- The active direct-pay Shop requests RuStore products once after the profile becomes ready at app startup. Opening Shop reuses the current in-process quote and bundled offer data; it does not start another product read. A player can explicitly retry discovery. Buying still fetches and validates the selected product with RuStore before opening checkout.
- A failed product refresh retains the last validated display quote. A successful response replaces it; a product that no longer matches the approved SKU/price is removed. When no RuStore quote is available, cards show the approved bundled price as a display-only fallback, marked **App price** in the offer detail. The Buy action stays unavailable until RuStore verification succeeds.
- The three Yandex Mobile Ads 8.6.0 dummy-loader `CS0414` warnings are removed in isolated SDK-enabled builds by `Release/Advertising/ApplyYandexDummyWarningFix.ps1`. It reads each `OnAdFailedToLoad` event before clearing it. The script hash-checks the original and patched files, preserves their `.meta` files, is idempotent, and rejects an unknown import. The advertising build boundary now pins the patched hashes. Apply the overlay after official SDK import and before Unity compilation; see `Release/Advertising/README.md`.

## Verification

- Unity 2022.3.62f3 direct purchase tests: **250 checks passed** (`Verification/Evidence/Review199/DirectPurchase132.json`), including one startup read, repeated Shop navigation, explicit retry, failed refresh, mismatch and display-only fallback.
- Unity 2022.3.62f3 advertising boundary: **25 checks passed** (`Verification/Evidence/Review199/AdvertisingCombined126.json`). This suite uses synthetic file observations; it is not a provider request or an ad impression.
- Signed Android v239 player build: **zero errors and zero player warnings** (`Verification/Evidence/Review199/Native.json`). The three `CS0414` diagnostics are absent from `Build239.log`; the remaining `CS0618` lines are Editor-only obsolete-API warnings. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox239.apk`, SHA-256 `5def334c5cea0d49a48369e14c4b8c7c6784ab117c7b7e9ecd9ce6671b93ac7d`.
- LDPlayer Android: v239 installed and Home/Shop/detail opened. The first Shop frame and a Home-to-Shop re-entry showed the bundled RUB price without a loading curtain (`Verification/Evidence/Review199/ShopFirst.png`, `ShopReentry.png`). With RuStore unavailable on this emulator, the detail showed **App price** and **Try again**, with no Buy action (`ShopDetail.png`). Focused logcat scan found no Android runtime exception signature.

## Limits

- The LDPlayer check did not observe a live RuStore quote or submit a purchase. The physical phone was disconnected for this review. The earlier physical sandbox purchase and reward checks are separate evidence.
- The older managed-server checkout path is still a separate mode. This change targets the active direct-pay build; its receipt audit and pending-purchase recovery remain bounded independent operations.
- The main source tree intentionally does not contain the imported Yandex SDK. Run the overlay for each fresh isolated SDK build after import. A newer SDK needs a fresh source review and hash update.
