# Storage cleanup audit — 2 November 2026

**Historical audit.** The current 4 November retention decisions and drive-space measurements are in `177_STORAGE_RETENTION_REVIEW.md`. In particular, its current Gradle-cache assessment supersedes the statement below that `E:\G129R` is the latest build cache.

## Result

The cleanup was authorized by the owner, but automatic approval review rejected both a guarded `Remove-Item -Recurse` of an old Unity clone and a guarded `Remove-Item` of one duplicate screenshot. The review response was `blocked by policy`. No files or folders were deleted, and this review did not change the approval policy. Six abandoned Unity batchmode/test-worker processes under `E:\.verification-cache\HOTR137` were stopped after their project paths were checked. No Unity Editor process was using the main project.

Before/after free space was approximately **C: 35.3 GiB** and **E: 9.76 GiB**. Directory sizes below are approximate file-byte totals from a no-follow scan; inaccessible files can make the totals slightly low. The main repository is `E:\Projects\Heart_of_the_Rain`.

## Manual deletion targets, in priority order

These are generated, superseded build workspaces or APKs. Select only the exact names shown in File Explorer. Do not delete either parent folder. Use Shift+Delete or empty the Recycle Bin afterward; ordinary Delete alone does not reclaim the drive space.

| Parent | Exact child names or files | Approx. reclaimable |
| --- | --- | ---: |
| `E:\.verification-cache` | `HOTR126`, `HOTR127`, `HOTR128`, `HOTR129`, `HOTR130`, `HOTR137` | 78.2 GiB |
| `E:\Projects\Heart_of_the_Rain\.verification-cache` | `Review116`, `Unity6LTS95`, `Review118`, `Ads85`, `Review98`, `Review104`, `Review117`, `Review107` | 132.8 GiB |
| `C:\` | `HOTR_Review124_Library`, `HOTR_Review124_LibraryX`, empty `HOTR_Review124_BuildAK` | 14.4 GiB |
| `E:\Projects\Heart_of_the_Rain\Unity\Builds` | Old `*.apk` and `*.aab` files only; retain small JSON reports | 5.6 GiB |
| `E:\Projects\Heart_of_the_Rain\Release\RuStore\Builds` | `HeartOfTheRain_DirectSandbox137.apk`, `HeartOfTheRain_DirectSandbox138.apk`, `HeartOfTheRain_DirectSandbox139.apk`, `HeartOfTheRain_DirectSandbox140.apk` | 1.1 GiB |

The project cache contains about **38.9 GiB in 152 APKs** and **23.4 GiB in 50,288 PNGs**. The first two rows remove most of those duplicated build and screenshot outputs while leaving the source project and curated evidence alone.

Optional after the first pass: `E:\Projects\Heart_of_the_Rain\Unity\Library` is 12.8 GiB of regenerable Unity imports/build cache. Deleting it will force a lengthy reimport on the next Editor launch. `C:\Users\shiny\.gradle` is 2.2 GiB; verify no other project needs it before removal. Do not clear the entire user Temp directory or system caches blindly.

## Keep

- The whole Git working tree apart from the specifically listed generated outputs; it has extensive uncommitted changes. Preserve `Unity/Assets`, all `.meta` files, `Backend`, `Release` configuration, `M67R4`, project documentation, and `Verification/Evidence`. The evidence directory is 37.4 GiB and contains 23,938 tracked files, so it was not classified as disposable.
- `E:\.verification-cache\HOTR136` (10.5 GiB): pinned input used by the current isolated build scripts.
- `C:\HOTR_Direct140\DirectSandbox04` (10.9 GiB): latest incremental Unity build workspace for signed v141.
- `Release\RuStore\Builds\HeartOfTheRain_DirectSandbox141.apk` (latest test APK), `HeartOfTheRain_FirstModeration130.apk` (submitted moderation build), and `HeartOfTheRain_Candidate136.apk` (current non-payment candidate).
- `E:\G129R` (9.1 GiB): Gradle user home used by the latest build; `E:\HeartRainUnity6LTS95`: installed Unity Editor/toolchain; `E:\Projects\Heart_of_the_Rain\.verification-cache\RdpEthernet20261101`: active RDP relay. Preserve signing keys and private custody under the user's profile.
- `E:\LDPlayer`, `E:\vm`, `E:\workstation`, `E:\HeartOfTheRain-Private`, downloaded design/source archives, and Windows/system folders were not classified as build waste.

The drive-root `G126A`, `G127Ads03`, `G127Ads04`, `G127Pay01`, `G128M`, `HR107G`, `HR116G_Build02`, `HR122U`, `HR125U`, `HR97G`, `HR97G2`, and `HR98G` total about 12.4 GiB of older Gradle/build workspaces. They were inventoried but left out of the first manual deletion set because this audit did not compare every embedded source snapshot against the working tree. `E:\G129R` is the current Gradle cache and must be kept.

## Verification after manual cleanup

Check the exact folder names before deleting, then compare free space in File Explorer or `Get-PSDrive C,E`. The project should still contain `Unity/Assets`, `Unity/ProjectSettings`, `Backend`, and the three retained APKs in `Release/RuStore/Builds`. Open the project or run a new build only after its active cache is intact. Re-running a Unity import/build is unnecessary solely to verify removal of old ignored clones.
