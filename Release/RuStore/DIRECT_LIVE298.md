# RuStore Journey repair candidate 0.9.132 (298)

Use `Builds/HeartOfTheRain_DirectLive298.apk` for `com.heartoftherain.game`. It is a signed, non-debug production update to code 297. Its Android version name is `0.9.132` and version code is `298`.

| Field | Verified value |
| --- | --- |
| APK SHA-256 | `515f78ec8ca2023398785f43595046bda6646c90cc076d8dabae6eabd9610e2e` |
| Release certificate SHA-256 | `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` |
| Unity build | 0 errors, 0 warnings; `sandbox:false`, `development:false`, `purchasesEnabled:true` |

The v297 release snapshot omitted Journey's `TA_Background` sprite binding while `JourneyLayout.Chrome` still requested it. `JourneyPage.Render` dereferenced the missing sprite, throwing `NullReferenceException` every frame and leaving the page blank. The isolated release snapshot now binds the existing approved `TA_Background.png` GUID `aad9493a907f5cf5aba91e7fb5831d55`, the same sprite used by Teams Access R4. The v298 build wrapper checks this binding before building, and the existing Unity `JourneyReview.Validate` test passed.

The realme accepted an in-place install over code 297 and retained Level 16 and 1,850 coins. Physical captures show Home, Journey chapters, Chapter 1 story, scroll to Chapter 2, and Journey after returning Home and reopening. The Android `Unity:E` and `AndroidRuntime:E` logs contained no errors during these checks. See `Verification/Evidence/Release298/` and `Codex_Handoff/Documentation/242_JOURNEY_RELEASE_REPAIR_REVIEW.md`.

This is a targeted repair based on the v297 production release snapshot. The unfinished portrait redesign in the main Unity source is not included. Live payments and commercial ads remain configured, but no purchase or ad was triggered in this repair test. Confirm the highest version code accepted in RuStore Console before upload; if it is already 298 or higher, increment again and rebuild.
