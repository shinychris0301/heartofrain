# Campaign replay and retry baseline

19 November 2026.

The floor objective now rebinds its sprite when gameplay reloads a board. Reload disposes the generated floor art, so the HUD must refresh the objective image even when the next board has the same goal families. The native Play Mode check reuses the production HUD with the current Level 49 and 50 floor art. It verifies sprite disposal, rebinding, fallback, and actual purple pixels after replacement.

Levels 21, 28, and 36 use the checked routes from Reviews 431, 440, and 448. The old fixtures failed before their first action because their opening fingerprints belonged to earlier board definitions. Unity regenerated the before and after fingerprints by playing the reviewed actions against the active definitions, verifying move costs and completing every goal. The Level 49 and 50 entries were preserved byte for byte. Saved board definitions and their archive hashes were preserved.

The general Editor suite uses a retained moss board for the growth test. Its campaign tests complete mandatory opening commands before checking ordinary moves or injected powers. Power-only openings use legal authored power taps. The suite retains all 535 cases and checks that replaying the same action preserves both the board and the RNG state.

The catalog validator now uses each level’s declared dimensions, including the eight-column Level 45. It rejects empty masks, duplicate cells, and out-of-range coordinates. Thirteen focused backend tests passed, including exact historical catalog pin resolution and versioned attempt checks. The checked-in backend catalog differs by source hash from all 50 current Unity definitions. Aligning the server catalog and qualifying the replay worker remain separate release work.

| Unity 2022.3.62f3 check | Result |
| --- | --- |
| General Editor regression | 535 checks passed after updating the fixtures. The initial run exposed 50 stale fixture assumptions. |
| Campaign openings and required replays | 50 openings passed. Levels 21, 28, 36, 49, and 50 cleared in 6, 11, 14, 16, and 10 actions. |
| Saved definitions | 795 checks across 50 levels passed. |
| Retry floor HUD | 38 Play Mode checks passed. The Level 49 and 50 captures retain 2,592 purple pixels after sprite replacement. |
| Connected Editor smoke | 17 checks passed on a transient profile, including gameplay launch, retry, loss, and fault release. |

The connected Editor smoke uses programmatic input. The HUD fixture exercises sprite replacement directly.

The Android baseline uses a separate Unity 2022.3.62f3 development package. The first build stopped at the advertising guard because the enabled configuration requires its matching SDK and build profile. The local baseline disables ads in the disposable copy. The second attempt passed that guard and stopped at the host's inherited Unity 6 SDK path, which lacks the expected command line tool.

With the pinned tools selected, the frozen 8,601-file snapshot passed player script compilation, asset processing, and ARM64 IL2CPP compilation. Gradle failed in `mergeExtDexDebug` while dexing `androidx.lifecycle:lifecycle-livedata-core:2.8.3` and also reported a stack overflow. The build produced no APK, so the subsequent phone and emulator discovery did not lead to an installation or device test.

The build wrapper failed while restoring the host's shared Unity Android tool preferences. Cleanup restored the SDK path recorded before the build and the effective Gradle path from the prior Unity 6 build. The wrapper had not saved the original Unity 2022 JDK and NDK paths or embedded-tool flags before changing them, so full preference restoration could not be verified. The main Unity source manifest matched before and after the build attempts.

- [Campaign checks](../../Verification/Evidence/IntegratedBaseline/CampaignChecks.json)
- [General Editor checks](../../Verification/Evidence/IntegratedBaseline/Native_Checks.json)
- [Saved-definition checks](../../Verification/Evidence/IntegratedBaseline/VersionedLevels117.json)
- [HUD checks](../../Verification/Evidence/IntegratedBaseline/RetryFloorHudChecks.json)
- [Level 49 retry icon](../../Verification/Evidence/IntegratedBaseline/Level49_Retry.png)
- [Level 50 retry icon](../../Verification/Evidence/IntegratedBaseline/Level50_Retry.png)
- [Connected Editor smoke](../../Verification/Evidence/IntegratedBaseline/Play_Smoke.json)
- [Source hashes](../../Verification/Evidence/IntegratedBaseline/Source_SHA256.json)
- [Android packaging log](../../.runtime/IntegratedBaseline/b20261119b/BuildToolchain/Unity.log)
- [Tool preference recovery](../../.runtime/IntegratedBaseline/b20261119b/ToolPreferenceRecoveryGradle.json)
