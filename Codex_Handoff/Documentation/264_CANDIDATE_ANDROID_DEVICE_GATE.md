# Review 264 — Android candidate-level device gate

10 November 2026

## Scope and build

The isolated Level 4 covered-floor and Level 7 Violet Bell JSON candidates were loaded through `GameplayScreen.VerificationLevelOverride` in a one-scene Android test build. The active campaign level files and hosted catalog were not changed. The first pass used LDPlayer (`emulator-5554`, Android 14 / OPPO PJJ110 profile) at 900×1600, in a separate Android user. The reference game's user and saved progress were not cleared. A later physical-phone pass is recorded below.

The isolated, signed preview APK is `.verification-cache/Review264/CandidateGameplay304.apk` (version `0.9.137-preview2`, code 304, SHA-256 `f86ef0aba4b66d59add3a64540f52f91b2c3423f0f7e60cdead43decaf2841bd`). [Native build receipt](../../Verification/Evidence/Review264/NativeBuild304.json): zero compiler errors and warnings. `apksigner verify` passed with the existing release certificate digest `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. This is a **test scene only**, although the established build guard labels its signed configuration `direct_live` and reports purchases enabled. It has no Home, Shop, ad or checkout flow and must not be submitted as a release APK. Burst AOT was disabled only in this isolated clone after the first Burst build stalled; the source project setting was not changed.

The first preview retained the native startup icon over the test scene and passed an invalid absolute screenshot path to Unity. The [test harness](../../Verification/Tools/Review264/CandidateDeviceHarness264.cs) now signals the native curtain after the gameplay frame, waits for the opening board, and uses a relative screenshot filename. The rebuilt v304 has visible Android captures: [Level 4 opening](../../Verification/Evidence/Review264/FloorOpeningAndroid.png) and [Level 7 opening](../../Verification/Evidence/Review264/VioletOpeningAndroid.png). Both show the 9-column board, the intended objective art and counts, and four tool buttons. The board geometries are 9×9 and 9×10 respectively. The captured sprites and HUD stay within the visible board and header in this emulator resolution. The app's own screenshot files are in Android's protected app storage; these two evidence images were captured externally with ADB.

## Android gameplay result

The [filtered on-device action trace](../../Verification/Evidence/Review264/AndroidTrace304.txt) records the actual `GameplayScreen` command path, settled board status and goals. After clearing logcat before the v304 run, `Unity:E`, `Unity:W` and `AndroidRuntime:E` returned no entries. The harness also reported zero managed errors/exceptions and no empty cells after settled actions.

| Candidate | Opening | Android result | Reference gap |
| --- | --- | --- | --- |
| Level 4 covered floor | 30 moves; 76 uncovered | Won after 9 accepted actions, 21 moves left, floor 0 | The reference's action-four bomb is absent. At the sixth recorded action, candidate has 24 moves / 41 uncovered, whereas the native reference has 24 / 40. |
| Level 7 Violet Bell | 30 moves; 63 flowers | Won after 10 accepted actions, 20 moves left, flowers 0 | Six gem cells still differ after the second action; the fifth recorded reference swipe is rejected on this board at 26 moves / 53 flowers. |

These are successful **automated candidate playthroughs**, not a human difficulty trial or a proof of rule parity. The action selector projects legal moves and chooses those that reduce the objective; it can exploit available powers better than a new player. The preview's model, rendering and HUD ran without a logged Android error, but the recorded reference transitions do not match. The result is therefore `TECHNICAL_PASS_REFERENCE_GAPS`, **not an integration pass**.

## Physical-phone follow-up

The realme RMX3938 was connected on 10 November and tested at 720×1600 on Android 16. A second **development-signed, one-scene package** (`com.heartoftherain.candidate264`) was built in the isolated E: clone so the installed production game (`com.heartoftherain.game`, version `0.9.132`, code 298) and its profile were never upgraded or cleared. The [phone build receipt](../../Verification/Evidence/Review264/PhoneNativeBuild264.json) reports zero Unity errors/warnings and APK SHA-256 `1d71020a37c942cca2bce9bc59b713fd334734e10cafb5ae021ca2cb2ce06632`. The release build gates were bypassed only inside this disposable preview clone; its live payment and ad entry points were absent from the one-scene test. This APK is not distributable.

The [phone Level 4 opening](../../Verification/Evidence/Review264/PhoneCandidateOpening.png) and [Violet during its first turn](../../Verification/Evidence/Review264/PhoneVioletOpening.png) show the objective icon, move count, board and four tool slots within the screen. A [mid-play Violet capture](../../Verification/Evidence/Review264/PhoneCandidateRerun.png) shows rendered powers/effects. The [live phone trace](../../Verification/Evidence/Review264/PhoneTrace264.txt) repeats the complete Android result: Level 4 won after nine accepted actions with 21 moves left; Level 7 won after ten with 20 moves left. The same Level 4 24/41 versus 24/40 gap and Level 7 rejected fifth swipe remain. The harness reported zero managed errors/exceptions. The [runtime summary](../../Verification/Evidence/Review264/PhoneRuntimeSummary264.json) records zero `Unity:E` and `AndroidRuntime:E` entries, but 40 Yandex native integration diagnostics from the separate development package, whose SDK adapters were not enabled. These logs do not establish an error-free production-ad path; that path was outside this gameplay test.

After capturing evidence, the separate candidate app was uninstalled. The production game remained installed at version `0.9.132` / code `298`.

## Integration decision

Keep both JSONs isolated. The active Level 4 and Level 7 files retain SHA-256 `B3756E4E1ED3B2496647542D2219112DBC7BC90F50B62AD0A0C0B85D09487240` and `00ECA76843C3F57CADF57F212DD4BE195BDC6CD7310F1FDCCC9193E1A532DC1A` respectively. Before activation, reproduce the missing Level 4 power/coverage result and the Level 7 second refill and fifth swipe using retained native frames, then rerun the reference sequence, bounded playability and human FTUE checks on the corrected candidate. Do not replace an active level or cut over the hosted catalog on the present evidence.
