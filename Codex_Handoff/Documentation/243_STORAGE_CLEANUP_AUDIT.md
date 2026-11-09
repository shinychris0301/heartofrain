# Storage cleanup audit — 9 November 2026

Later read-only check on 9 November: the 93 superseded FontOptionF APKs and the OfflineEvents229 `Library` below were observed absent; E: free space was about 42.4 GiB. This report remains the earlier audit. See `244_E_DRIVE_STORAGE_REVIEW.md` for the current E-only direction and remaining targets.

The owner requested removal of unused assets, screenshots, logs and obsolete builds. The workspace was inventoried read-only. E: had **4.74 GiB free** and C: **32.58 GiB free** at the end of the audit. An agent deletion attempt was rejected by automatic approval review with **“blocked by policy”** before any file was removed. This report records verified manual cleanup targets; it does not claim deletion.

## Verified manual cleanup targets

| Target | Contents and estimated recovery | Retain |
| --- | --- | --- |
| `E:\Projects\Heart_of_the_Rain\Unity\Builds\FontOptionF` | Remove the **93** `.apk` files other than the two listed at right. They are superseded Unity sandbox builds totaling **26.49 GiB**. No release v298 APK is in this directory. | `HeartOfTheRain_DirectSandbox199.apk` and `HeartOfTheRain_DirectSandbox292.apk` |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\OfflineEvents229\Game\Library` | Regenerable Unity import/build cache, about **12.16 GiB**. The offline-events source clone is outside this `Library`. No Unity process was using it at audit time. | Keep sibling `Assets`, `Packages`, `ProjectSettings`, `UIClarityReports`, and `Verification/Evidence/OfflineEvents229`. |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\Gameplay75\PowerFrames` | Older raw power-up screenshots and metadata, about **0.50 GiB**. No direct references to this cache path were found in current reports or scripts. | Keep the curated `Verification/Evidence/Gameplay75` directory. |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\Gameplay75\FirstFinalRegressionFailure` | Older failed-run raw frames and a log, about **0.46 GiB**. No direct references to this cache path were found in current reports or scripts. | Keep the curated `Verification/Evidence/Gameplay75` directory. |

The first two targets can reclaim about **38.65 GiB**; the two raw-frame folders add about **0.96 GiB**. In File Explorer, remove the selected old APK files and the exact named directories with Shift+Delete after verifying the displayed path. Do not delete the enclosing `FontOptionF`, `OfflineEvents229`, `Gameplay75`, `.verification-cache`, or project directories. Keep `.verification-cache/Gameplay75/BeforeIdleSamplingFix`: the Gameplay75 handoff explicitly archives its original APK and native/build evidence there.

## Asset review

`Unity/Assets` contains 3,472 non-meta files totaling about **0.70 GiB**. It contains no `.zip`, `.unitypackage`, `.log`, `.bak`, or `.tmp` debris. The largest Dariya celebration atlases and mesh data are referenced by the M68 celebration catalog/runtime. The 8 MiB Nunito TMP asset is still used by an Editor font-comparison probe, although the production Start Level label uses Rubik. Image and font GUID bindings can also be resolved through serialized assets or runtime Resources loading. No source asset was proven safe to delete in this pass; preserve assets and their `.meta` files.

## Retain

- `Release/RuStore/Builds/HeartOfTheRain_DirectLive298.apk`: current signed code 298 release candidate.
- `.verification-cache/Live293/Game`: current production release snapshot and its Unity Library, used to build v298.
- `Unity/Library`: current main-project import cache; deleting it would force a large reimport and is not necessary for this cleanup.
- `Verification/Evidence/MatchVillains237`: active reference-app research evidence (about 24.9 GiB); keep its native recordings and level registry.
- `.git`, private signing custody, and other Unity projects or toolchains outside this workspace.

Curated `Verification/Evidence` folders often have direct links from reports; do not delete their images by extension alone. Older raw verification caches can be reviewed separately once the two high-confidence targets are removed.
