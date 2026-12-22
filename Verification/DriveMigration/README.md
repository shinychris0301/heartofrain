# Building Golden Heart from F:

The active checkout is `F:\Projects\Heart_of_the_Rain`. Open the **Unity** subfolder in Unity 2022.3.62f3. The separate Unity 6 installation supports the existing RuStore packaging project. Keep the main project on its pinned editor version.

## Unity 6 release check and migration follow-up

Later on 16 December 2026, the Unity 6000.3.27f1 editor on F: built a signed, non-debuggable ARM64 package with all 500 levels through the existing release wrapper. Windows now registers that editor and its uninstaller on F:. The isolated validation package passed verification of the certificate, 16 KB alignment, both scenes, ZIP contents and chapter artwork. This local build reused the version and package ID of build 424. Keep the validation package separate from the store artifact. The original signed APK remained unchanged. No deployment, device installation or publication occurred.

The private backups are under `F:\HeartOfTheRain-Private`. The build, review and project archives are under `F:\HOTR_Archive`. Earlier QA workflows use separate working copies under `F:\HOTR_BuildTemp`. The local verification report is `F:\HOTR_Migration\Phase2\MigrationReport.md`.

## Unity 2022 QA verification on 16 December 2026

The [Android QA package](../../Unity/Builds/DriveMigration/GoldenHeart-Fresh-QA.apk) and [verification record](Checks.json) came from the F: checkout. The package is 307,364,717 bytes. The [Unity log](../../Unity/Builds/DriveMigration/Unity.log) records a successful player export. The [Gradle log](../../Unity/Builds/DriveMigration/Gradle.log) records successful offline assembly. The project still uses the [existing release procedure](../../Release/RuStore/BuildCampaignUpdate.py). Signed build 424 stayed in place. There was no deployment, installation, or device test.

| Check | Result |
| --- | --- |
| Unity source comparison | All 10,904 files accounted for. The only 103 differences were drive letters in verification code. The source matched its pre-build hashes after the tests. |
| Clean Unity Editor runs | 500 main campaign routes and 700 retry routes passed. |
| Managed Seeker survey | 13,340 power inputs and 52,225 flights. No unserved targets or test exceptions. |
| Android APK | Signature v2, ZIP integrity, both enabled scenes and ARMv7 Unity library verified. The packaged game assembly matched the new player assembly byte for byte. |
| Old drive references | None in the four fresh Unity and Gradle logs or in 687 active verification scripts. |
| RuStore input check | 5,667 source inputs and 500 live levels validated. |
| Python | Both virtual environments resolve locally. Checked 13 launchers, 25 pinned packages and 5,339 package record hashes. |

### Backend findings

The local service run passed 1,160 of 1,162 tests on the first attempt. One staging backup case failed while replacing a snapshot receipt. The entire staging operations module passed on rerun, including 20 consecutive passes of that case. The reason for the intermittent file replacement failure remains unconfirmed.

The other test requires a specific approved replay worker. Its separate run rejected the checked-in catalog. The [existing Level 17 difference](../Evidence/Review269/HostedCatalogDrift.json) is identical on both drives. The historical worker expects 13 moss tiles and the checked-in backend catalog has 12. The worker passed with an isolated fixture that matched the historical catalog SHA-256 exactly. No live service or saved catalog was changed.

### Local migration records

The F: copy has long Git paths enabled. The Unity SDK, NDK, JDK and Gradle preferences that referred to the old tool installation now point to the matching tools on F:. The Windows user PATH no longer includes 29 nonexistent project-generated .NET tool directories. The original settings, inherited Unity Library and virtual environment backups remain under `F:\HOTR_Migration`. The `Checks` subfolder contains the local changed-file list and test records. After VS Code switched to `F:\Projects\Heart_of_the_Rain` on 16 December 2026, the approved cleanup removed `E:\Projects\Heart_of_the_Rain` and `E:\HOTR_BuildTemp`. The campaign input check passed again from F: with both old directories absent. The cleanup records are in `F:\HOTR_Migration\Retirement`.

## Reproduce the Android QA build

Close Unity before starting. The exporter temporarily switches the editor’s shared SDK and Gradle preferences to the tools bundled with 2022.3.62f3. It restores the prior selections when the editor exits. Run these commands in PowerShell in the F: checkout.

```powershell
.\.venv\Scripts\python.exe -B Release\RuStore\BuildCampaignUpdate.py --check-inputs
.\.venv\Scripts\python.exe -B Verification\DriveMigration\BuildAndroid.py
```

The [build script](BuildAndroid.py) creates a unique `F:\HOTR_BuildTemp\Fresh-*` directory. It copies and hashes only `Unity/Assets`, `Unity/Packages` and `Unity/ProjectSettings` before adding the [QA exporter](FreshAndroidQA.cs). Unity must import into a new Library. The build uses the enabled launch scenes, the campaign source and a separate Android ID, `com.heartoftherain.migration500`. It targets ARMv7, OpenGLES3, Android API 26 or higher, and uses the development Mono player. Ads are off in the disposable project and the exported Android project omits native VK login. The package uses a debug signature and cannot update the RuStore app.

The run directory holds `GoldenHeart-Fresh-QA.apk`, `SHA256.txt`, `Source.json`, `APKBadging.txt`, `Signature.txt`, `Unity.log` and `Gradle.log`. The script verifies the package ID, signature, ZIP integrity, Unity native library and copied APK digest. It removes the generated Gradle project after verification.

## Local dependencies

| Location | Purpose |
| --- | --- |
| `F:\HOTR_BuildTemp\Chapter5Campaign\UPM` | Unity 2022 package cache |
| `F:\HeartRainUnity6LTS95\6000.3.27f1\Editor` | Existing Android packaging tools, SDK 36, JDK and Gradle 9.3.1 |
| `F:\HOTR_FontGradleCache` and `F:\HOTR_GradleDependencies` | Writable Gradle home and read-only dependency cache for offline assembly |
| `F:\HOTR_BuildTemp\QAAndroidUser` | Isolated debug signing and Android user data |
| `F:\HOTR_BuildTemp\GoldenHeartFullQA371\Game` and `F:\HOTR_BuildTemp\IntegratedCampaign361` | Separate RuStore staging project and build workspace |
| `F:\AndroidDev\Sdk\platform-tools` | Android device utilities |

Unity 2022 and the base Python installation remain installed on the system drive. Use the local `.venv` and `Backend\.venv` interpreters. LDPlayer is optional. Its launcher is resolved from `HOTR_LDCONSOLE`, the executable search path or the registered installation.

For gameplay checks, follow the [Seeker replay instructions](../Campaign/SeekerReview/Routes/README.md). Historical build receipts, archived tools and art generation records preserve their original paths. New builds use the active project and the directories listed here.
