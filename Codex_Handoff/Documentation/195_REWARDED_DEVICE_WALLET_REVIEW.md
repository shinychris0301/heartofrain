# Review 195 — Android wallet readiness and rewarded video

Date: 5 November 2026

## Finding

The direct-wallet startup failure seen on isolated LDPlayer `emulator-5556` is not reproducible on the connected realme RMX3938 with the **same signed v230 APK**. The LDPlayer instance advertises x86_64 plus ARM64 through `libhoudini`; the APK installs as ARM64. Android shell `curl` reaches `/readyz` (200) and a deliberately invalid identity POST reaches the API (422), while Unity identity calls on that emulator fail before an HTTP response with `Cannot connect to destination host`. The specific cause within LDPlayer/Unity transport is not established. No production transport or reward rule was changed on this evidence.

Unity's [Android compatibility documentation](https://docs.unity3d.com/2022.3/Documentation/Manual/android-requirements-and-compatibility.html) explicitly does not support Android emulators as an acceptance target. LDPlayer remains useful for visual inspection, but the release network and reward gate uses a physical device.

The realme upgraded from v219 to v230 with `adb install -r` without clearing app data. Home displayed Level 21, 20/50 chapter progress, 5/5 lives and the existing wallet; Daily Gift, Rain Cup, Wellworks and the Home video shortcut were available. The phone's Shop showed `Смотреть видео` with the wallet ready.

## Physical rewarded-video run

1. Before: Shop showed **245.8K** coins and an enabled **400-coin** optional video offer.
2. The consent panel was accepted, a genuine Yandex video played to its end card, and the end card was closed without following its install link.
3. After: Shop showed **246.2K**, consistent with a 400-coin grant; the ten-minute countdown was **9:46** when captured. The header abbreviates large balances, so the screenshot alone does not prove an exact raw-wallet delta. The model's exact +400 and duplicate-key assertions passed in review 194.
4. Pressing **Проверить** during cooldown left the balance at 246.2K, kept the countdown moving (9:16 in the follow-up capture), and did not open another ad.
5. After force-stop and relaunch, Home still showed 246.2K and the video plate said **Позже**. Shop continued the cooldown at **7:33**. This confirms the visible grant and cooldown survived restart.

No focused `E/Unity` or `AndroidRuntime` errors appeared after the run. Evidence: `Verification/Evidence/Review195/PhoneShopBefore.png`, `PhoneAdAfterConsent.png`, `PhoneShopResult.png`, `PhoneRepeatCheck.png`, and `PhoneShopRestart.png`.

## Remaining limits

- This run covers one successful real ad and immediate duplicate prevention. Review 196 later observed second and third same-local-day claims plus the visible daily cap across restart. Early-close/no-reward, the next-day reset, and behavior after reinstall remain untested live.
- The LDPlayer Unity connection mismatch remains a test-environment issue; do not use its unready wallet as proof of a production-device failure. A native x86_64 development build or a separate emulator may isolate the cause if emulator coverage is required.
- The local-day limit is a client-side usability rule, not a fraud-resistant server entitlement. This review did not alter that approved model.
