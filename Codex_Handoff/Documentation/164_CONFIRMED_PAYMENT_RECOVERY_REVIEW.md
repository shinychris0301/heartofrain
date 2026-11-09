# Confirmed RuStore payment interruption — 4 November 2026

## Result

The owner-approved internal sandbox test exercised a process exit **after a correlated RuStore purchase was confirmed and before the local wallet grant**. A separate signed QA build (versionCode 179) contained a one-shot exit at that exact point for `hotr_coins_1000`; the project source and the final installed build do not contain that hook.

On the connected realme RMX3938RU, the RuStore sheet visibly said “Тестовая покупка.” The 1,000-coin Successful scenario returned to the launcher at the fault point. The wallet displayed 246.8K beforehand, 247.8K after reopening, and 247.8K after a second force-stop/relaunch. This is consistent with one recovered grant and no repeat grant. The Home label rounds the balance; the release app's private journal was not extracted, so the captures do not establish the exact final coin digit.

## Final device state and artifacts

- The QA-only build was replaced immediately with the normal signed, non-development sandbox versionCode 180 (`0.9.180`), built from the project's `DirectPurchaseCoordinator.cs` with matching SHA-256 and no QA hook.
- Version 180 installed as an in-place update, launched, and retained the 247.8K Home wallet, Level 13 and five lives. The installed package reports versionCode 180, minimum API 26 and target API 36.
- Final APK: `Unity/Builds/Review164/HeartOfTheRain_DirectSandbox180.apk`, SHA-256 `3c3eb722af4680eca38481d918770e8d9e7e78662c0aa85d428fa0d3b8f11e17`. `Native.json` records zero build errors and four warnings. Three recurring compiler warnings refer to unused Yandex dummy-client fields; one Android SDK diagnostic warning is also in the build log.
- Captures: `Verification/Evidence/Review164/Before.png`, `SandboxScenario.png`, `AfterRecovery.png`, `StandardBuild.png`. They contain no payment tokens or card details.

## Limits and next gates

The fault injection was a controlled QA-only process exit. A real power loss or OS kill at every possible journal write boundary was not sampled. The log marker immediately before `Application.Quit()` was not retained by Android logcat, so the evidence is the narrow probe condition, visible launcher transition, recovery result and stable repeated launch. The prior Review163 uncertain order remains subject to normal provider reconciliation; the displayed 1,000-coin rise is not a private-journal receipt audit.

Banking-app return, provider refund/reversal handling on a physical device, cross-device wallet restoration, and production payment acceptance remain open. This sandbox result does not authorize production publication.
