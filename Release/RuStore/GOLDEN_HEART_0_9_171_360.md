# Золотое сердце: Легенда Мурома

Signed update prepared for RuStore on 22 November 2026. The Android display name is «Золотое сердце: Легенда Мурома».

- Version name `0.9.171`, version code `360`. The owner confirmed `313` as the highest code in RuStore Console.
- Production package `com.heartoftherain.game`. Signed arm64 APK for Android API 26+, targeting API 36. The signature, ZIP integrity, and 16 KiB alignment passed.
- SHA-256 `368eb9d51e51757d1dbc0baf32b5681c43ea1a0eb5ce90e965e509eca2bc27d9`. 271,047,124 bytes.
- [Signed APK](Builds/GoldenHeart_0.9.171_360.apk) · [Build receipt](../../Verification/Evidence/RuStoreFull360/VerifiedApk.json) · [Android name and package verification](../../Verification/Evidence/RuStoreFull360/VerifiedRussianLabel.json)

## RuStore Console

1. Open the existing app, `com.heartoftherain.game`, and select **Загрузить версию**. Use `GoldenHeart_0.9.171_360.apk`. The APK signature matches the archived build 313, and its SHA-256 matches the file installed on the realme for Test Bank. [RuStore update instructions](https://www.rustore.ru/help/developers/publishing-and-verifying-apps/app-publication/new-version-app)
2. Use **Золотое сердце: Легенда Мурома** in the listing name field and paste the Russian text from **Что нового?** below. The title fits RuStore's 30-character limit. [RuStore listing guidance](https://www.rustore.ru/developer/blog/kartochka-prilozheniya-v-rustore-chto-proverit-pered-moderaciej)
3. After the Console accepts the APK and listing details, send the version for moderation. [RuStore APK requirements](https://www.rustore.ru/help/developers/publishing-and-verifying-apps/app-publication)

Console upload and moderation are pending.

## Checks

- Unity passed 1,918 narrative checks, 1,898 launch checks, and 795 saved-level checks across 50 levels. [Unity results](../../Verification/Evidence/RuStoreFull360/NativeTitleChecks.json)
- The APK resolves the exact Russian title in all 88 Android label checks. The launcher inherits that label. All 50 boards and the portrait finale are present. Build 359 provides the earlier full gameplay, rewarded-ad and interstitial test evidence, whose runtime sources are carried forward. [Previous build review](GOLDEN_HEART_0_9_171_359.md)
- The signed APK upgraded LDPlayer from 359 to 360 with the saved profile intact. Android App Info shows the full Russian title. A cold launch returned to Home at Level 3 with 950 coins and two completed levels. [Install receipt](../../Verification/Evidence/RuStoreFull360/LDPlayer/Install360.json) · [Android launch verification](../../Verification/Evidence/RuStoreFull360/LDPlayer/AndroidTitle360.json) · [Android App Info](../../Verification/Evidence/RuStoreFull360/LDPlayer/AndroidAppInfo360.png)
- The hosted Teams directory, name and ID searches, and standings exclude the QA team. LDPlayer confirmed the empty recommendations state. The eight existing memberships remain available on the existing staging deployment. Payments and ads use the APK's direct integrations. [Live Teams verification](../../Verification/Evidence/RuStoreFull359/LaunchPreflight/VerifiedLiveTeams.json) · [Android verification](../../Verification/Evidence/RuStoreFull359/LDPlayer/CheckoutAndTeams359.json)
- The finalized Russian Privacy, Terms, and Support pages are live with verified HTTPS hashes. [Publication record](../PolicyLaunch20261122/PUBLISHED.md)
- The realme upgraded from 358 to the verified signed 360 APK with its saved profile intact. RuStore showed the **Test purchase** label for the 99 ₽, 1,000-coin offer, and Test Bank completed the Faster Payments sandbox checkout. The game displayed **Purchase confirmed** and credited the 1,000 coins once. After a cold restart, the wallet held 7,450 coins, the new receipt was acknowledged, and there were no pending purchases. [Handset install](../../Verification/Evidence/RuStoreFull360/RealmeRelease/Install360.json) · [Test Bank retest](../../Verification/Evidence/RuStoreFull360/RealmeRelease/TestBankRetest360.json)
- The earlier 359 regression passed 35 of 36 Unity suites. The Teams visual suite still reported the same 165 glyph and edge flags as prior builds. [Regression results](../../Verification/Evidence/RuStoreFull359/NativeRegressionSummary.json)

## Что нового

Обновили оформление игры и историю первых глав. Переработали уровни 1–50, обновили цели и подсказки. Добавили Колесо призов и улучшили получение наград. После завершения первой главы открывается новая сцена с Дарьей, а на главном экране появляется иллюстрация второй главы.
