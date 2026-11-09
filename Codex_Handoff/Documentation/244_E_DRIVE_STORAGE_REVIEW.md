# E-drive storage review — 9 November 2026

The owner directed all future project work and generated data to E:. Do not use the historical C: project copy for future tasks. Windows itself may still run installed system components from C:; this direction governs project paths and artifacts.

Automatic approval review rejected deletion of one exact obsolete C: sandbox APK with **“blocked by policy.”** No agent deletion occurred. No alternate deletion mechanism was used. After the owner's E-only direction, the C: scan was stopped and no further C: project paths were inspected or modified.

## Current E: findings

At the final read-only check, E: had about **42.4 GiB free**. The previous 93 old FontOptionF APKs and the offline-events Unity Library were observed absent. The signed v298 production APK and the release snapshot remain present.

| Exact E: target for manual cleanup | Size | Why it is safe to regenerate or discard |
| --- | ---: | --- |
| `E:\HOTR_FontGradleCache\caches\9.3.1\transforms` | **48.28 GiB** | Gradle's generated transforms; no Unity/Gradle build was running. The current build script sets `GRADLE_USER_HOME` to the E: parent, so a future build will recreate what it needs on E:. Keep sibling `modules-2`, `jars-9`, and the parent cache. |
| `E:\.verification-cache\HOTR136\Candidate01\Game\Library` | **9.70 GiB** | Old Unity import cache for the v136 candidate. The source `Assets`, `Packages`, and `ProjectSettings` remain outside this Library. Historical Review136/137 scripts may need a reimport if rerun. |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\Gameplay75\PowerFrames` | **0.50 GiB** | Retired raw power-up frames with no direct references found in current reports/scripts. Keep curated Gameplay75 evidence and the archived `BeforeIdleSamplingFix` baseline. |
| `E:\Projects\Heart_of_the_Rain\.verification-cache\Gameplay75\FirstFinalRegressionFailure` | **0.46 GiB** | Retired failed-run raw frames and log with no direct references found in current reports/scripts. Keep curated Gameplay75 evidence. |

These E: targets total about **58.94 GiB**. In File Explorer, verify each exact path before Shift+Delete. Do not delete their parent directories. The active `.verification-cache/Live293/Game` release snapshot, `Release/RuStore/Builds/HeartOfTheRain_DirectLive298.apk`, `Unity/Assets` and `.meta` files, `.git`, `E:\HOTR_FontLib`, and active `Verification/Evidence/MatchVillains237` research are retained.

## Source assets and signing

`Unity/Assets` is about 0.70 GiB. Its largest animation atlases, mesh and font data have runtime or Editor references, and no import archives or temporary logs were found there. No Unity source asset was proven unused, so none was removed.

The owner subsequently approved the v298 signing wrapper's existing read of `%LOCALAPPDATA%\HeartOfTheRain\ReleaseSigning\RuStore`, normally on C:. The protected keystore and password remain there. The wrapper now checks that its project, APK, logs, Unity/Java toolchain, Gradle home and temporary build path are on E:, and sets process-scoped `TEMP`, `TMP` and `TMPDIR` to `E:\HOTR_BuildTemp\Release` before the signed build. The signing secret is still passed only through the child process environment; it is not copied into the repository or an APK.
