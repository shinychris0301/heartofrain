# Golden Heart 0.9.171 · RuStore candidate 359

Build 360 supersedes this APK for release with the Russian Android title. [Latest signed candidate](GOLDEN_HEART_0_9_171_360.md)

22 November 2026. The signed APK is built and verified. Console code, public Teams discovery, and policy checks are complete. The signed-in checkout retest on 359 remains open.

## Candidate

- APK [GoldenHeart_0.9.171_359.apk](Builds/GoldenHeart_0.9.171_359.apk). Package `com.heartoftherain.game`, version name `0.9.171`, version code `359`.
- SHA-256 `ed3f6980c4868c7c294a9243024432f2d77945e69faaf1f8003812dc8900bce8`. 271,047,060 bytes. The signature matches the existing release certificate.
- Non-development arm64 build for Android API 26 or later, targeting API 36. ZIP alignment and every native load segment passed the 16 KiB alignment checks. The packed build includes direct RuStore Pay, commercial Yandex ads, and the updated Chapter 1 finale. The 50 level definitions match candidate 358. [Build receipt](../../Verification/Evidence/RuStoreFull359/VerifiedApk.json) · [Packaged audit](../../Verification/Evidence/RuStoreFull359/PackagedUpdate.json) · [Device compatibility](../../Verification/Evidence/RuStoreFull359/DeviceCompatibility.json)
- The main Unity project had version name `0.9.170` and code `337`. Its Player Settings now match this candidate. The signed build used the existing E: release workspace and the approved Windows signing wrapper.

## Version-code check

The owner confirmed `313` as the highest version code in RuStore Console, including pending uploads. The verified release APK has code `359`, the existing package name and the existing signing certificate. It clears the version-code requirement. [Public listing](https://www.rustore.ru/catalog/app/com.heartoftherain.game) · [RuStore APK requirements](https://www.rustore.ru/help/en/developers/publishing-and-verifying-apps/app-publication)

## Verification

| Area | Result |
| --- | --- |
| Unity regression | 35 of 36 suites passed. All 50 board openings and checked clears passed. The model ran 300 additional attempts with zero faults. The latest portrait finale, save recovery, tutorials, navigation, Shop, checkout, ad lifecycle, in-game Continue, events, wheel and booster tests passed. The Teams visual suite repeated the same 165 glyph and edge assertions as v341 and v344. |
| Backend | 1,138 local tests passed. The optional pinned native-worker integration was skipped. Public health, readiness, privacy, terms and support returned HTTP 200. |
| Signed APK on LDPlayer | All three tutorials, the five main tabs, both pages of the Chapter 1 story, settings, Daily Gift, Wellworks, Rain Cup, prize spins and a booster purchase were exercised. Levels 1 and 2 were cleared with normal Android inputs using the QA inventory. A cold offline launch showed the reconnect message. Play Offline opened Home at Level 3 with 950 coins and the claimed daily gift retained. Network access was restored in the emulator. |
| Commercial ads | The rewarded ad displayed three cards, then closed and credited one 50-coin reward. An interstitial appeared after the first Level 2 win and closed to Home. |
| RuStore checkout | The offer and retry opened. This emulator did not obtain an authenticated RuStore quote, so the sign-in fallback remained visible. Unity passed 261 purchase checks. Candidate 358 passed Test Bank settlement on the realme. Candidate 359 still needs its own signed-in purchase retest. |
| Physical handset | The realme connection lost ADB authorization and then disconnected. The v358 installation and its save were left intact. |

The first LDPlayer launch encountered an IL2CPP cache and save folders owned by a previous Android app UID. The old folders were moved aside in the dedicated QA instance. The same APK relaunched with a fresh emulator QA save. The old save files were retained.

[Unity results](../../Verification/Evidence/RuStoreFull359/NativeRegressionSummary.json) · [Backend results](../../Verification/Evidence/RuStoreFull359/BackendSummary.json) · [Android results](../../Verification/Evidence/RuStoreFull359/LDPlayer/Result.json)

## Launch preflight

- The hosted directory, searches, and team standings now exclude the specific QA team by its stable ID. Live authenticated HTTPS checks confirmed the exclusion and all eight memberships. The 82-test backend regression run covered ordinary teams with a matching name, rename, pagination, and existing members' access. The host still runs its staging binding. [Teams deployment](../../Verification/Evidence/RuStoreFull359/LaunchPreflight/TeamsApply.json) · [Live verification](../../Verification/Evidence/RuStoreFull359/LaunchPreflight/VerifiedLiveTeams.json)
- The updated Russian Privacy, Terms, and Support edition is published. Independent checks matched all three intended bodies over HTTPS. The text describes 359+ behavior and scopes earlier versions to their installed behavior. [Publication record](../PolicyLaunch20261122/PUBLISHED.md)
- The installed v359 LDPlayer APK displayed an empty Teams directory for a nonmember after the hosted update. The 1,000-coin offer still showed the RuStore sign-in message after retry, so the signed-in Test Bank retest remained open. The prior build 358 completed the Test Bank test on the realme. [Device receipt](../../Verification/Evidence/RuStoreFull359/LDPlayer/CheckoutAndTeams359.json)


## Что нового

Обновили оформление игры и историю первых глав. Переработали уровни 1–50, обновили цели и подсказки. Добавили Колесо призов и улучшили получение наград. После завершения первой главы открывается новая сцена с Дарьей, а на главном экране появляется иллюстрация второй главы.
