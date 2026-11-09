# Direct RuStore Pay release candidate 1.0.0

**Superseded by version code 296.** The v295 physical Shop check exposed a stale “Shop preview · sample prices” footer; review239 corrected it and built a clean signed replacement with the same version name. Do not upload v295.

8 November 2026. The owner requested a signed RuStore update with live Pay and Yandex units, temporary removal of VK sign-in UI, and no refund action. The owner then set the public version to **1.0.0**. The resulting Android version code is **295**, above the previously installed 294. The package and release signer are unchanged.

## Implemented

- Added an explicit `direct_live` build channel. It requires `HOTR_DIRECT_PAY132`, `HOTR_DIRECT_LIVE293`, `HOTR_HIDE_VK293`, the RuStore Pay 11.1.0 binding, real Yandex units, IL2CPP ARM64, API 26–36, release signing, and a non-development build. It rejects sandbox, demo, and first-moderation defines. Direct purchases use a local durable intent and provider-confirmed one-step result; they do not ask the staging backend to credit an SDK report.
- Hid VK entry points in the account and provider views for this build. The connected guest account and recovery-code controls remain available. The Android VK build input is disabled. No VK authorization flow was tested or represented as fixed.
- Kept the existing live Yandex rewarded unit `R-M-20291714-1` and interstitial unit `R-M-20291714-2`; demo units are rejected by the live build gate.
- Staged the approved nine-column campaign source for levels 21–30 and 41–50, retaining the original artwork and level JSON as versioned resources for saved attempts. Active texture paths are separate and `.meta` GUIDs for existing files are retained.
- Set the public app version to `1.0.0` in project settings and the signed build. The release APK is `Release/RuStore/Builds/HeartOfTheRain_DirectLive295.apk`.

The client contains no refund-request action in the direct purchase flow. It continues to observe post-sale provider status so a revoked transaction can be flagged for review; this does not initiate a refund or debit an existing wallet.

## Verification

- Unity 6 Editor direct-purchase suite: **255 checks passed**, including all 12 SKUs' full reward quantities, duplicate callbacks, acknowledgement retry, restart recovery, live-mode non-sandbox intent/receipt, price/type mismatch, and daily Special limits. `Verification/Evidence/Release294/DirectPurchase.json`.
- Unity 6 Editor saved-level compatibility: **460 checks across 50 levels passed**. Old level hashes and artwork remain available for an interrupted saved attempt. `Verification/Evidence/Release294/VersionedLevels117.json`.
- Active campaign source audit: **50/50 levels**, nine columns each, 30 nine-row and 20 eleven-row layouts, 50 distinct configurations and 50 matching masks. `Verification/Evidence/Release294/CampaignAudit.json`.
- The 1.0.0 APK passed `aapt` package/version checks and `apksigner verify`; signer SHA-256 is `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. APK SHA-256 is `319f836c5f87c390ae995fbf5754a115f3320bffa26686659588347744a9a196`. `Verification/Evidence/Release295/Artifact.json`.
- Installed in place on the connected realme. Android reports versionName `1.0.0`, versionCode `295`; Home retained Level 16 and 1,850 coins after upgrade. Shop opened with ruble-priced offers. The account screen showed no VK sign-in controls. See `Verification/Evidence/Release295/RealmeHome.png`, `RealmeShop.png`, and `RealmeAccount.png`.
- On v295, the 199 ₽ Rainy Day bundle opened RuStore's native one-step checkout with the correct product and price. The signed-in Console tester saw RuStore's **Test purchase** marker, as expected for that account. I backed out without submitting payment. The wallet remained at 1,850 coins. The game retained the uncertain invoice for later status checking and then offered Continue shopping; see `Verification/Evidence/Release295/RealmeCheckoutLoaded.png`, `RealmePurchaseStatus.png`, and `RealmeAfterCancel.png`. This observation proves SDK sheet wiring and safe non-credit on cancellation, not a real-money transaction.
- Immediately preceding version 294, with the same payment and ad code, loaded a real advertiser rewarded video on that realme and credited exactly 400 coins (1,450 to 1,850), then returned the Watch action to ready. See `Verification/Evidence/Release294/RealmeAd2.png` and `RealmeRewardSettled.png`. Interstitial was configured with the live unit but was not triggered in this 1.0.0 device pass.

Unity compiled and exported the Android project, but its first integrated Gradle `:launcher:packageRelease` attempt failed twice on this PC without a nested cause in the Unity log. Running that generated Gradle project separately with `--no-daemon --stacktrace` succeeded. The separately assembled APK was validated and installed; this packaging fallback is recorded in `Verification/Evidence/Release295/GradlePackageStacktrace.log` and `Artifact.json`. Do not describe the integrated Unity build as a clean pass.

## Remaining release checks

- No real-money transaction was submitted in this pass. The signed APK is configured for live Pay; a Console tester with Test mode ON will still see a sandbox checkout because RuStore controls that account mode. Verify one live low-value purchase and its exactly-once credit through an authorized non-test account before broad rollout.
- The public backend health endpoint still reports `mode: staging`, `productionEnabled: false`. Social features and server account recovery therefore still depend on staging operations. Direct purchases do not depend on that backend, but the whole app cannot be called a fully production-configured backend deployment.
- A fresh install, all 50 levels on Android, and the live interstitial timing were not exhaustively exercised in this pass. The evidence above is scoped to the tests actually run. Do not remove local purchase journals when cleaning storage.
