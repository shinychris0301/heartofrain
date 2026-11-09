# RuStore update candidate 1.0.0 (295)

**Superseded. Do not upload this APK.** Use `DIRECT_LIVE296.md` and `Builds/HeartOfTheRain_DirectLive296.apk`; v296 fixes the stale Shop preview footer and has a clean Unity Android build.

Upload `Builds/HeartOfTheRain_DirectLive295.apk` as an **update** to `com.heartoftherain.game` after confirming the existing Console app and signing certificate. Do not upload the older v294 APK.

| Field | Value |
| --- | --- |
| Version name | `1.0.0` |
| Android version code | `295` |
| APK SHA-256 | `319f836c5f87c390ae995fbf5754a115f3320bffa26686659588347744a9a196` |
| Release certificate SHA-256 | `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` |
| RuStore Console application | `2063777840` |

This channel uses direct RuStore Pay with non-sandbox purchase intents and the live Yandex units `R-M-20291714-1` and `R-M-20291714-2`. VK sign-in controls are hidden. No client refund-request function is shipped; passive post-sale status observation remains. The signed-in test account will continue to see **Test purchase** because its Console tester mode is ON. It does not indicate that this APK is a sandbox build.

The APK was signed, checked with `aapt` and `apksigner`, installed over the previous build on the realme, and opened with progress and wallet intact. A 199 ₽ native RuStore sheet opened and was cancelled without credit. A real advertiser rewarded ad in the preceding code-equivalent v294 build credited 400 coins. See `Codex_Handoff/Documentation/238_DIRECT_LIVE_1_0_0_RELEASE_REVIEW.md` for the exact test scope and packaging fallback.

**Open release risks:** no non-test live-money transaction or v295 five-level interstitial was performed; the social/account backend currently reports staging mode. Complete those operational checks before broad rollout.
