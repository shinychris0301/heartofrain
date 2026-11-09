# Direct live release candidate 1.0.0 / Android code 296

8 November 2026. This replaces the v295 APK. Physical inspection of the live Shop found a stale “Shop preview · sample prices” footer. `ShopCheckoutUi86.Apply` searched for `preview-note` in `frame.chrome`, but `ShopLayout` creates it in `frame.content`, so the live checkout text never replaced the preview copy. The lookup now targets the actual content element. A focused test requires the device-only note in that element without changing product price logic.

## Artifact

`Release/RuStore/Builds/HeartOfTheRain_DirectLive296.apk` is the submission candidate. Its version name is **1.0.0**, Android version code **296**, package `com.heartoftherain.game`, min API 26, target API 36, and release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. APK SHA-256: `e6fa103b373c9aef427699795ea73fbba32046835de7869d718c4417fe16bc0c`.

The explicit `direct_live` profile uses RuStore Pay without sandbox purchase intents, commercial Yandex rewarded/interstitial IDs, and hidden VK sign-in controls. It contains no client refund-request action; passive provider status observation remains. See review238 for architecture and the exact source changes.

## Verification

- Unity 6 signed Android build: `PASS_DIRECT_LIVE293`, **0 errors, 0 warnings**, non-development, custom signed, purchases enabled, `sandbox:false`. `Verification/Evidence/Release296/Native.json`.
- Independent `aapt` verified package, version, API levels and no debuggable manifest attribute. `apksigner verify --print-certs` verified the expected release signer. The APK SHA-256 was checked separately.
- Unity 6 direct-purchase Editor suite: **256 checks passed**, now including the live Shop footer, all 12 offers' exact currency/tool rewards, no double grants, price/type checks, daily Special limits, restart recovery, and acknowledgement retries. `Verification/Evidence/Release296/DirectPurchase.json`.
- The 50-level 9-column source audit and 460-check saved-level Editor suite passed in review238; no board data changed between v295 and v296.
- Installed over v295 on the connected realme: Android reports `1.0.0`/`296`; Home retained Level 16 and **1,850 coins**. Physical Shop scroll shows all six coin packs at 99/299/499/899/1599/2999 ₽ and the corrected “Purchases stay on this device” footer. See `Verification/Evidence/Release296/RealmeHome.png` and `RealmeShopFooter3.png`.
- The v295 native RuStore sheet opened the 199 ₽ Rainy Day product with a **Test purchase** marker because the phone account remains an enabled Console tester. It was cancelled without credit, leaving the 1,850-coin balance unchanged. v296 preserves that Pay path; a separate v296 charge was not submitted. The v294 code-equivalent Yandex rewarded ad showed a real advertiser creative and credited 400 coins.

## Limits before broad rollout

No non-test live-money transaction, v296 interstitial completion, or all-level Android playthrough was performed in this pass. The public social/account backend still reports staging mode. These are operational checks, not evidence that v296 is a sandbox APK. The earlier cancelled test checkout left an uncertain invoice for later provider reconciliation; the wallet was not credited and the Shop can continue. Keep the local purchase journal and investigate any transaction that remains unresolved.
