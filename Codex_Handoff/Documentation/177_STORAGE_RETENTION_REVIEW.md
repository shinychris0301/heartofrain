# Storage retention review — 4 November 2026

This is a read-only classification of generated build data on C: and E:, plus the cleanup the owner performed in File Explorer. The live project, release inputs, and curated comparison evidence are retained. Automatic approval review rejected the agent's guarded deletion attempts with `blocked by policy`; the agent did not change that policy or use another tool to bypass it.

## Space reclaimed

| Drive | Before | After first manual cleanup | Change |
| --- | ---: | ---: | ---: |
| C: | 0.39 GiB free | 29.29 GiB free | +28.90 GiB |
| E: | 125.26 GiB free | 128.51 GiB free | +3.25 GiB |

The owner removed `C:\Users\shiny\.gradle\caches\9.3.1\transforms` (old generated Gradle transforms, about 28.84 GiB) and twelve superseded `Unity\Builds\FontOptionF\HeartOfTheRain_DirectSandbox186.apk` through `...197.apk` files (about 3.25 GiB). The signed v198 fallback and installed v199 APK remain. C: later measured 28.78 GiB free after a Unity Editor check recreated some cache.

The owner then removed `E:\G129R` and `E:\HOTR_Gradle`. Both paths were verified absent afterward, while `E:\HOTR_FontGradleCache` and `E:\HOTR_FontLib` remained. E: free space rose from 128.51 to **157.60 GiB** (another 29.09 GiB). C: was 28.67 GiB free at this check.

The owner also removed the old `E:\Projects\Heart_of_the_Rain\.verification-cache\FontOptionF\Unity6Library`; E: then reached **167.57 GiB free**. The active `E:\HOTR_FontLib` junction target remained, and the signed v199 APK still matched SHA-256 `96993ff464a98d6429c7b4cf192111aa40774185d1b4c7fae6b7c6bcb6622fc2`.

**5 November follow-up:** the owner removed the four retired project cache directories `Connected84`, `ServerGameplay83`, `Review99` and `Review101`. All four paths were verified absent; E: free space rose to **172.84 GiB**. The active Library, current Gradle cache and v199 APK were still present. The ten older drive-root Gradle folders listed below remained at this check.

The owner subsequently removed all ten older E: drive-root Gradle homes listed below. All ten paths were verified absent; E: free space rose to **179.07 GiB**. The current `E:\HOTR_FontGradleCache`, active Unity Library, and signed v198/v199 APKs remained. C: measured 28.30 GiB free.

The owner then removed nine obsolete APKs from `Unity\Builds\Review126`, `Review127`, `Review128`, `Review163`–`Review167`, and four superseded APKs from `Release\RuStore\Builds`. All thirteen paths were verified absent. The submitted `HeartOfTheRain_FirstModeration130.apk`, FontOptionF v198/v199 APKs and small review reports remained. The final measured free space was **C: 28.27 GiB, E: 182.72 GiB**—approximately 85 GiB more combined free space than the first measurement.

## Further generated data reviewed

These are exact candidate paths, not parent-drive deletion instructions. Their sizes are approximate file-byte totals. Remove them in File Explorer only after checking the exact names; Shift+Delete avoids filling the Recycle Bin. Some older review scripts would need regenerated caches if rerun.

| Exact path or group | Size | Assessment |
| --- | ---: | --- |
| `E:\G129R` | 24.87 GiB | **Removed by owner.** Old Gradle user home from review 129; v199 uses `E:\HOTR_FontGradleCache`. |
| `E:\HOTR_Gradle` | 4.11 GiB | **Removed by owner.** Earlier Gradle user home superseded by the v199 cache. |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\FontOptionF\Unity6Library` | 9.95 GiB | **Removed by owner.** Older Unity 6 import cache; the active isolated build Library is the junction to `E:\HOTR_FontLib`. |
| `E:\G126A`, `G127Ads03`, `G127Ads04`, `G127Pay01`, `G128M`, `HR107G`, `HR116G_Build02`, `HR97G`, `HR97G2`, `HR98G` | about 6.2 GiB combined | **Removed by owner.** Old Gradle homes for earlier reviews. |
| Project `.verification-cache` children `Connected84`, `ServerGameplay83`, `Review99`, `Review101` | about 5.25 GiB combined | **Removed by owner.** Retired test workspaces and raw captures; curated counterparts remain under `Verification/Evidence`. Historical runners would need to regenerate these caches. |
| `Unity\Builds\Review126`, `Review127`, `Review128`, `Review163`–`Review167` APKs | 2.58 GiB combined, nine files | **Removed by owner.** JSON reports and current v198/v199 APKs remain. |
| `Release\RuStore\Builds\HeartOfTheRain_Candidate136.apk` and `HeartOfTheRain_DirectSandbox141.apk`, `...143.apk`, `...144.apk` | about 1.07 GiB combined | **Removed by owner.** The submitted `HeartOfTheRain_FirstModeration130.apk` remains. |

## Retain

- `Unity/Assets` and every `.meta`, `Unity/ProjectSettings`, `Backend`, `Release` configuration, `Verification/Evidence`, documentation and the extensive uncommitted Git worktree. A scan found no `.zip`, `.unitypackage`, `.log`, `.bak` or `.tmp` files under `Unity/Assets` that could be removed as obvious import debris. No approved artwork was deleted.
- `E:\HOTR_FontLib` (11.06 GiB): active `C:\HOTR_Direct140\DirectSandbox04\Game\Library` junction target; `E:\HOTR_FontGradleCache` (1.99 GiB): latest verified Android build cache; `C:\HOTR_Direct140\DirectSandbox04`: current isolated build workspace; the main `Unity\Library` (12.83 GiB): current Editor import cache.
- `E:\HeartRainUnity6LTS95` (current Unity 6000.3.27f1 Android toolchain), `E:\LDPlayer`, `E:\vm`, `E:\workstation`, `E:\HeartOfTheRain-Private`, and Windows/system folders.
- `E:\.verification-cache\HOTR136` (10.49 GiB) while older Review136/137 preparation scripts still point to it; `E:\HR122U` and `E:\HR125U` until their sealed source snapshots are compared; `HeartOfTheRain_FirstModeration130.apk`, `Unity\Builds\FontOptionF\...198.apk` and `...199.apk`.
- Project `.verification-cache\Gameplay74` (1.71 GiB) holds a specifically archived earlier comparison APK named in the Gameplay74 handoff. It remains until that archive is copied into curated evidence or its retention decision is made explicitly.
- `E:\HeartRainUnity6_94` (23.6 GiB) is a historical Unity 6000.6.6f1 installation with Android Build Support. Its `Unity.exe` matches the 6000.6.6f1 Editor on C: by SHA-256, but that C: copy lacks Android Build Support. The current v199 build uses the separate Unity 6000.3.27f1 Android toolchain. Removal of the historical installation should go through Unity Hub after confirming no other project needs it; it is not disposable cache.

The repository already ignores `Unity/Library`, `Unity/Builds` and `.verification-cache`, so no additional source-control rule is needed. No game/runtime code changed as part of this storage pass.

After the confirmed removals, the project's ignored `.verification-cache` totals about 33.09 GiB, including 16.5 GiB in 72 APKs, 9.33 GiB in 12,071 raw PNGs and 0.33 GiB in 3,245 logs. These are separate from the curated `Verification/Evidence` files. Whole retired review folders are safer cleanup units than a global extension-based delete, because some cached APKs and source snapshots are named by historical replay scripts.

For subsequent isolated Unity 6 Android builds, set the process-scoped `GRADLE_USER_HOME` to `E:\HOTR_FontGradleCache` before launching the Editor build. v199 used that cache successfully. Without this setting, Gradle can recreate its large transforms cache on C:. Keep the active `C:\HOTR_Direct140\DirectSandbox04\Game\Library` junction pointing to `E:\HOTR_FontLib`.
