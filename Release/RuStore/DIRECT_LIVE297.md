# RuStore update candidate 0.9.131 (297)

Upload `Builds/HeartOfTheRain_DirectLive297.apk` for `com.heartoftherain.game`. It supersedes the rejected v296 upload because Android version code **297** is higher than **296**. The user-facing version name is **0.9.131**, as requested.

| Field | Verified value |
| --- | --- |
| APK SHA-256 | `6d9ee0e8482d99ab74b5cd5a79cc4956263c89e7aba2405c8021b690bb92fca4` |
| Release certificate SHA-256 | `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` |
| Package | `com.heartoftherain.game` |
| Version name / code | `0.9.131` / `297` |
| Minimum / target Android API | 26 / 36 |

The existing local release key was created by `Release/Signing/manage_release_signing.py`. Its password is held under the current Windows account at `%LOCALAPPDATA%\HeartOfTheRain\ReleaseSigning\RuStore\password.dpapi`; the portable backup intentionally does not include it. The key passed a private-key signing challenge before this build. `BuildDirectLive297.py` passes it to the Unity child process without printing or recording the password. The temporary duplicate password-prompt script from the initial investigation was removed.

The signed Unity 6 Android build reported **zero errors and zero warnings**, `sandbox:false`, `development:false`, custom signing, and purchases enabled. `aapt` confirmed the package, version and API levels; `apksigner` confirmed the same release certificate as v296. The APK SHA-256 matches the Unity receipt. See `Verification/Evidence/Release297/Native.json` and `Unity6Signed297.log`.

The first PowerShell launcher returned before the GUI Unity process exited; that Unity process completed the build and wrote the clean receipt. The launcher now waits for Unity with `Start-Process -Wait`, and the completed artifact passed its separate `-VerifyOnly` check. No second build was needed.

The realme accepted an in-place install over code 296, reports code 297/name 0.9.131, and launched to Home with Level 16 and 1,850 coins preserved. `Verification/Evidence/Release297/RealmeHome.png` is the physical screenshot. No payment or ad was triggered during this version-only smoke test.

This artifact was rebuilt from the verified v296 release snapshot. The unfinished portrait visual concept in the main Unity source was deliberately excluded from this RuStore update. Production Pay and commercial Yandex configuration remain the v296 release configuration; live transaction behavior was not retested in v297. Confirm the highest code already accepted by RuStore Console before upload—if it exceeds 296, another increment is required.
